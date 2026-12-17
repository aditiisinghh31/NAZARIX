using System.Text.RegularExpressions;
using Nazarix.Application.DTOs;

namespace Nazarix.Application.Services;

/// <summary>
/// Deterministic regex-based dark pattern rule matcher shared across text and visual claim workflows.
/// </summary>
public static partial class DarkPatternRuleEngine
{
    private sealed record DetectionRule(
        string Id,
        string Category,
        string Severity,
        Regex Pattern,
        string Explanation,
        string Recommendation);

    private static readonly Regex NegationPattern = NegationRegex();

    private static readonly IReadOnlyList<DetectionRule> Rules =
    [
        new(
            "URG-001",
            "Urgency pressure",
            "Medium",
            UrgencyRegex(),
            "Time-sensitive language may pressure shoppers into making a quick decision without comparing alternatives.",
            "Check whether the deadline is genuine and whether the offer changes after it expires."),
        new(
            "SCA-001",
            "Scarcity pressure",
            "Medium",
            ScarcityRegex(),
            "A scarcity message can create pressure by suggesting that the product may soon become unavailable.",
            "Look for clear stock information and avoid rushing solely because of this message."),
        new(
            "SOC-001",
            "Social proof pressure",
            "Low",
            SocialProofRegex(),
            "Popularity claims may influence decisions by suggesting that other shoppers are choosing this product.",
            "Check whether the claim has a clear time period or verifiable context."),
        new(
            "CHG-001",
            "Hidden or additional charges",
            "High",
            ChargesRegex(),
            "Additional charges may increase the final price beyond the amount initially presented.",
            "Review the complete checkout total before placing your order."),
        new(
            "SUB-001",
            "Subscription or continuity",
            "High",
            SubscriptionRegex(),
            "Recurring billing terms may lead to future payments if shoppers do not notice the renewal conditions.",
            "Check the renewal amount, billing frequency and cancellation process."),
        new(
            "CHO-001",
            "Potentially manipulative choice",
            "Medium",
            ChoiceRegex(),
            "The wording may frame declining an offer as an unreasonable or undesirable choice.",
            "Compare both choices and make sure declining an offer does not hide another consequence.")
    ];

    public static IReadOnlyList<DetectedSignalDto> Analyze(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return [];
        }

        var findings = new List<DetectedSignalDto>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var rule in Rules)
        {
            foreach (Match match in rule.Pattern.Matches(source))
            {
                if (!match.Success)
                {
                    continue;
                }

                var sourceStart = match.Index;
                var sourceEnd = sourceStart + match.Length;
                var sentenceStart = Math.Max(
                    Math.Max(source.LastIndexOf('.', Math.Max(0, sourceStart)), source.LastIndexOf('!', Math.Max(0, sourceStart))),
                    Math.Max(
                        Math.Max(source.LastIndexOf('?', Math.Max(0, sourceStart)), source.LastIndexOf(';', Math.Max(0, sourceStart))),
                        source.LastIndexOf('\n', Math.Max(0, sourceStart)))) + 1;

                var beforeInSentence = source[sentenceStart..sourceStart];
                if (NegationPattern.IsMatch(beforeInSentence))
                {
                    continue;
                }

                var dedupKey = $"{rule.Id}:{sourceStart}:{sourceEnd}";
                if (!seen.Add(dedupKey))
                {
                    continue;
                }

                findings.Add(new DetectedSignalDto(
                    EvidenceId: $"VTL-{findings.Count + 1:000}",
                    RuleId: rule.Id,
                    Category: rule.Category,
                    Severity: rule.Severity,
                    Evidence: match.Value,
                    Context: ExtractSentence(source, sourceStart),
                    SourceStart: sourceStart,
                    SourceEnd: sourceEnd,
                    Explanation: rule.Explanation,
                    Recommendation: rule.Recommendation));
            }
        }

        return findings;
    }

    private static string ExtractSentence(string source, int index)
    {
        var start = Math.Max(
            Math.Max(source.LastIndexOf('.', index), source.LastIndexOf('!', index)),
            Math.Max(
                Math.Max(source.LastIndexOf('?', index), source.LastIndexOf(';', index)),
                source.LastIndexOf('\n', index))) + 1;

        int[] candidateEnds =
        [
            source.IndexOf('.', index),
            source.IndexOf('!', index),
            source.IndexOf('?', index),
            source.IndexOf(';', index),
            source.IndexOf('\n', index)
        ];

        var validEnds = candidateEnds.Where(pos => pos != -1).ToArray();
        var end = validEnds.Length > 0 ? validEnds.Min() : source.Length;
        return source[start..end].Trim();
    }

    [GeneratedRegex(@"\b(?:hurry|act now|limited time|offer ends|ends in \d+|buy now or miss out|buy immediately|last chance|only today|deal expires|countdown timer)\b", RegexOptions.IgnoreCase)]
    private static partial Regex UrgencyRegex();

    [GeneratedRegex(@"\b(?:only\s+\d+\s+(?:items?\s+)?(?:left\s+in\s+stock|left|remaining|in\s+stock)|limited stock|almost sold out|selling fast|few items left|low stock)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ScarcityRegex();

    [GeneratedRegex(@"\b(?:\d+\s+people\s+(?:are\s+)?(?:viewing|watching)\s+this|popular choice|trending now|bought by \d+|customers are viewing|people have this in their cart)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SocialProofRegex();

    [GeneratedRegex(@"\b(?:convenience fee|handling fee|platform fee|mandatory fee|service charge|additional charges apply|extra charges at checkout)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ChargesRegex();

    [GeneratedRegex(@"\b(?:auto[- ]?renew(?:s|al)?|automatically renew(?:s|ed)?|renew automatically|subscription\s+(?:automatically\s+)?renew(?:s|al)?|recurring payment|billed every month|free trial then|charged after trial)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SubscriptionRegex();

    [GeneratedRegex(@"\b(?:no thanks, i (?:prefer|want) to pay more|i don't want to save|continue without (?:discount|savings)|skip savings)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ChoiceRegex();

    [GeneratedRegex(@"\b(?:no|not|never|without|isn't|aren't|doesn't|don't|cannot|can't|won't|is\s+not|are\s+not|does\s+not|do\s+not|will\s+not)\b(?:\s+\w+){0,5}\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex NegationRegex();
}
