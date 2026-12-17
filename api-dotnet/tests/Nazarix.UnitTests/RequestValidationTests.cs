using System.ComponentModel.DataAnnotations;
using Nazarix.Application.DTOs;
using Nazarix.Domain;

namespace Nazarix.UnitTests;

public sealed class RequestValidationTests
{
    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model);
        Validator.TryValidateObject(model, context, results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void CreateRequest_ValidPayload_PassesValidation()
    {
        var request = new CreateSavedEvidenceRequest
        {
            EvidenceId = "EV-URG-001-0",
            RuleId = "URG-001",
            Category = "Urgency pressure",
            Severity = "Medium",
            Evidence = "Hurry",
            Context = "Hurry!",
            SourceStart = 0,
            SourceEnd = 5,
            Explanation = "Explanation",
            Recommendation = "Recommendation",
            PageUrl = "https://example.com/item",
            ReviewStatus = ReviewStatuses.NeedsReview
        };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void CreateRequest_InvalidUrlAndSourceRange_FailsValidation()
    {
        var request = new CreateSavedEvidenceRequest
        {
            EvidenceId = "EV-URG-001-5",
            RuleId = "URG-001",
            Category = "Urgency pressure",
            Severity = "Critical",
            Evidence = "Hurry",
            Context = "Hurry!",
            SourceStart = 10,
            SourceEnd = 5,
            Explanation = "Explanation",
            Recommendation = "Recommendation",
            PageUrl = "ftp://invalid.example.com",
            ReviewStatus = "Bogus"
        };

        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateSavedEvidenceRequest.SourceEnd)));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateSavedEvidenceRequest.Severity)));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateSavedEvidenceRequest.PageUrl)));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateSavedEvidenceRequest.ReviewStatus)));
    }

    [Fact]
    public void CreateRequest_EmbeddedCredentialsInPageUrl_FailsValidation()
    {
        var request = new CreateSavedEvidenceRequest
        {
            EvidenceId = "EV-URG-001-0",
            RuleId = "URG-001",
            Category = "Urgency pressure",
            Severity = "Medium",
            Evidence = "Hurry",
            Context = null,
            SourceStart = 0,
            SourceEnd = 5,
            Explanation = "Explanation",
            Recommendation = "Recommendation",
            PageUrl = "https://user:secret@example.com/item"
        };

        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(CreateSavedEvidenceRequest.PageUrl)));
    }

    [Fact]
    public void UpdateReviewRequest_InvalidStatus_FailsValidation()
    {
        var request = new UpdateEvidenceReviewRequest { ReviewStatus = "Approved" };

        var errors = Validate(request);
        Assert.Single(errors);
    }

    [Fact]
    public void UpdateReviewRequest_RowVersionValidation_AcceptsValid8ByteAndRejectsInvalid()
    {
        var valid = new UpdateEvidenceReviewRequest
        {
            ReviewStatus = ReviewStatuses.Reviewed,
            RowVersion = Convert.ToBase64String(new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 })
        };
        Assert.Empty(Validate(valid));

        var badBase64 = new UpdateEvidenceReviewRequest
        {
            ReviewStatus = ReviewStatuses.Reviewed,
            RowVersion = "not-valid-base64!!!"
        };
        Assert.Contains(Validate(badBase64), e => e.MemberNames.Contains(nameof(UpdateEvidenceReviewRequest.RowVersion)));

        var wrongLength = new UpdateEvidenceReviewRequest
        {
            ReviewStatus = ReviewStatuses.Reviewed,
            RowVersion = Convert.ToBase64String(new byte[] { 1, 2, 3 })
        };
        Assert.Contains(Validate(wrongLength), e => e.MemberNames.Contains(nameof(UpdateEvidenceReviewRequest.RowVersion)));
    }
}
