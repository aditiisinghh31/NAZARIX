using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Domain;

namespace Nazarix.Application.Services;

public interface IEthicalMirrorService
{
    IReadOnlyList<EthicalCriterionDefinitionDto> GetCriteriaDefinitions();

    Task<EthicalMirrorAssessmentResponse> AssessAsync(
        AssessMerchantRequest request,
        Guid? ownerId,
        CancellationToken cancellationToken = default);
}

public sealed class EthicalMirrorService(ISavedEvidenceRepository evidenceRepository)
    : IEthicalMirrorService
{
    private sealed record CriterionSpec(
        string Id,
        string Label,
        string Description,
        int Weight,
        string ActionIfImpaired);

    private static readonly IReadOnlyList<CriterionSpec> Specs =
    [
        new(
            "PRICE-DISCLOSURE",
            "Upfront Total Price Disclosure",
            "All mandatory taxes, service charges, and delivery costs are shown before the final checkout step.",
            25,
            "Audit checkout steps for convenience/service fees and verify total price before entering payment details."),
        new(
            "CANCEL-CLARITY",
            "Clear Cancellation & Renewal Terms",
            "Subscription cadence, renewal price, and a straightforward cancellation method are visibly disclosed.",
            20,
            "Locate the recurring billing schedule and document cancellation steps before confirming purchase."),
        new(
            "SYMMETRIC-CHOICE",
            "Symmetric Accept & Decline Choices",
            "Opt-out buttons use neutral wording and comparable visual prominence rather than confirm-shaming.",
            20,
            "Review opt-out prompts carefully and verify declining offers does not trigger unwanted defaults."),
        new(
            "URGENCY-VERIFIABILITY",
            "Verifiable Urgency & Stock Claims",
            "Countdown timers and low-stock badges reflect observable terms rather than artificial pressure.",
            15,
            "Cross-check countdown offers after refresh and compare competitor listings before rushing."),
        new(
            "SOCIAL-PROOF-CONTEXT",
            "Attributed Social Proof & Reviews",
            "Viewer counts or purchase badges disclose timeframe and sample scope.",
            10,
            "Treat unattributed popularity claims cautiously and rely on independent product specifications."),
        new(
            "OPT-IN-ADDONS",
            "Opt-In Only Extras & Add-Ons",
            "Warranties, protection plans, and shipping add-ons require explicit user selection.",
            10,
            "Inspect the cart line items before checkout to ensure no preselected add-ons remain attached.")
    ];

    private static readonly IReadOnlyList<AnalysisCapabilityDto> ReportedCapabilities =
    [
        new(
            "Evidence-backed Decision Clarity rubric",
            true,
            "Calculates an objective 0-100 Decision Clarity Score from 6 weighted consumer transparency criteria and tracks verified vs. unverified criteria coverage."),
        new(
            "Authenticated Evidence Studio cross-referencing",
            true,
            "When signed in and a valid Page URL is supplied, matches host-linked SavedEvidence records owned by your account to surface active unreviewed signals."),
        new(
            "Live merchant crawling & external trust-registry lookup",
            false,
            "Not available on this host: NAZARIX does not crawl external merchant websites, inspect live checkout DOMs remotely, or query third-party corporate trust registries.")
    ];

    public IReadOnlyList<EthicalCriterionDefinitionDto> GetCriteriaDefinitions()
        => Specs.Select(s => new EthicalCriterionDefinitionDto(s.Id, s.Label, s.Description, s.Weight)).ToList();

    public async Task<EthicalMirrorAssessmentResponse> AssessAsync(
        AssessMerchantRequest request,
        Guid? ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var merchantName = request.MerchantName.Trim();
        string? normalizedPageUrl = null;
        string? targetHost = null;

        if (!string.IsNullOrWhiteSpace(request.PageUrl))
        {
            normalizedPageUrl = request.PageUrl.Trim();
            if (!Uri.TryCreate(normalizedPageUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new DomainValidationException("Page URL must be a valid http:// or https:// address.");
            }

            targetHost = uri.Host;
        }

        var inputMap = new Dictionary<string, EthicalCriterionInputDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in request.Criteria)
        {
            if (string.IsNullOrWhiteSpace(entry.CriterionId))
            {
                throw new DomainValidationException("CriterionId is required.");
            }

            inputMap[entry.CriterionId.Trim()] = entry;
        }

        var breakdown = new List<EthicalCriterionResultDto>(Specs.Count);
        var actions = new List<string>();
        var rawScore = 0;
        var verifiedCount = 0;

        foreach (var spec in Specs)
        {
            inputMap.TryGetValue(spec.Id, out var input);
            var status = input?.Status ?? "Unverified";
            var note = string.IsNullOrWhiteSpace(input?.EvidenceNote) ? null : input!.EvidenceNote!.Trim();

            var (points, rationale) = status switch
            {
                "Observed" => (spec.Weight, "Positive transparency evidence observed and verified."),
                "Unclear" => ((int)Math.Round(spec.Weight * 0.4, MidpointRounding.AwayFromZero), "Partial or ambiguous disclosure noted; human confirmation recommended."),
                "ViolationObserved" => (0, "Transparency gap or potentially manipulative friction observed."),
                _ => (0, "Criterion has not been verified yet; excluded from positive score credit.")
            };

            if (status != "Unverified")
            {
                verifiedCount++;
            }

            if (status is "Unclear" or "ViolationObserved")
            {
                actions.Add(spec.ActionIfImpaired);
            }

            rawScore += points;
            breakdown.Add(new EthicalCriterionResultDto(
                CriterionId: spec.Id,
                Label: spec.Label,
                Weight: spec.Weight,
                Status: status,
                EarnedPoints: points,
                Rationale: rationale,
                EvidenceNote: note));
        }

        var linkedEvidenceCount = 0;
        var activeHighSeverityCount = 0;

        if (ownerId.HasValue && !string.IsNullOrWhiteSpace(targetHost))
        {
            var ownerRecords = await evidenceRepository.GetAllByOwnerAsync(ownerId.Value, cancellationToken);
            var hostMatches = ownerRecords
                .Where(r => !string.IsNullOrWhiteSpace(r.PageUrl)
                    && Uri.TryCreate(r.PageUrl, UriKind.Absolute, out var savedUri)
                    && string.Equals(savedUri.Host, targetHost, StringComparison.OrdinalIgnoreCase))
                .ToList();

            linkedEvidenceCount = hostMatches.Count;
            var activeRecords = hostMatches
                .Where(r => string.Equals(r.ReviewStatus, ReviewStatuses.NeedsReview, StringComparison.OrdinalIgnoreCase))
                .ToList();

            activeHighSeverityCount = activeRecords.Count(r => string.Equals(r.Severity, "High", StringComparison.OrdinalIgnoreCase));

            if (activeRecords.Count > 0)
            {
                // Deduct 5 points per unreviewed host finding (up to 25) so saved dark-pattern evidence visibly lowers clarity.
                var penalty = Math.Min(25, activeRecords.Count * 5);
                rawScore = Math.Max(0, rawScore - penalty);
                actions.Insert(0, $"Review {activeRecords.Count} open Saved Evidence item(s) linked to {targetHost} (-{penalty} clarity adjustment).");
            }
        }

        var maxScore = Specs.Sum(s => s.Weight);
        var coveragePercent = (int)Math.Round((double)verifiedCount * 100 / Specs.Count, MidpointRounding.AwayFromZero);

        var clarityBand = rawScore >= 80
            ? "High Clarity"
            : rawScore >= 50
                ? "Mixed Transparency"
                : "Low Clarity";

        var summary = $"{merchantName} achieved a Decision Clarity Score of {rawScore}/{maxScore} ({clarityBand}) with {coveragePercent}% of criteria verified.";
        if (linkedEvidenceCount > 0)
        {
            summary += $" Cross-referenced {linkedEvidenceCount} saved Evidence Studio record(s) for {targetHost}.";
        }

        if (actions.Count == 0 && verifiedCount == Specs.Count)
        {
            actions.Add("All transparency criteria verified cleanly; keep Evidence Studio updated if checkout terms change.");
        }
        else if (verifiedCount < Specs.Count)
        {
            actions.Add($"Complete verification for {Specs.Count - verifiedCount} remaining unverified criterion(a) before relying on the clarity band.");
        }

        return new EthicalMirrorAssessmentResponse(
            MerchantName: merchantName,
            PageUrl: normalizedPageUrl,
            DecisionClarityScore: rawScore,
            MaxPossibleScore: maxScore,
            VerifiedCoveragePercent: coveragePercent,
            ClarityBand: clarityBand,
            Summary: summary,
            LinkedEvidenceCount: linkedEvidenceCount,
            ActiveHighSeverityEvidenceCount: activeHighSeverityCount,
            CriteriaBreakdown: breakdown,
            PriorityActions: actions.Distinct(StringComparer.Ordinal).ToList(),
            Capabilities: ReportedCapabilities,
            Disclaimer: "Decision Clarity Score summarizes user-verified criteria and any host-matched Saved Evidence records owned by the user; it is not an external certification or legal rating.");
    }
}
