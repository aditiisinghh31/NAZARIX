using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace Nazarix.Infrastructure.Reporting;

public sealed class QuestPdfEvidenceReportGenerator : IEvidencePdfReportGenerator
{
    private static readonly string[] DevanagariFontCandidatePaths =
    [
        "/System/Library/Fonts/Supplemental/Devanagari Sangam MN.ttc",
        "/System/Library/Fonts/Supplemental/DevanagariMT.ttc",
        "/System/Library/Fonts/Kohinoor.ttc",
        "/System/Library/Fonts/Supplemental/Arial Unicode.ttf",
        "/usr/share/fonts/truetype/noto/NotoSansDevanagari-Regular.ttf",
        "/usr/share/fonts/opentype/noto/NotoSansDevanagari-Regular.ttf"
    ];

    private static readonly string? RegisteredHindiFontFamily;

    static QuestPdfEvidenceReportGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
        RegisteredHindiFontFamily = TryRegisterDevanagariFont();
    }

    public static bool SupportsDevanagariFont => !string.IsNullOrWhiteSpace(RegisteredHindiFontFamily);

    public byte[] Generate(EvidenceReportDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var isHindi = string.Equals(model.Language, "hi", StringComparison.OrdinalIgnoreCase);
        var isBilingual = string.Equals(model.Language, "bilingual", StringComparison.OrdinalIgnoreCase);
        var baseStyle = BuildBaseTextStyle(model.Language);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(baseStyle);

                page.Header().Column(col =>
                {
                    col.Item().Background("#070C18").Padding(14).Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("NAZARIX · CONSUMER PROTECTION INTELLIGENCE")
                                .FontSize(8).Bold().FontColor("#65DEDB");
                            left.Item().PaddingTop(4).Text(model.ReportTitle)
                                .FontSize(16).Bold().FontColor("#EDF3FF");
                        });

                        row.ConstantItem(150).AlignRight().Column(right =>
                        {
                            right.Item().Text(L(isHindi, isBilingual, "Generated UTC", "रिपोर्ट समय (UTC)"))
                                .FontSize(8).FontColor("#91A1B8");
                            right.Item().Text(model.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture))
                                .FontSize(9).Bold().FontColor("#EDF3FF");
                        });
                    });
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(10);

                    // Report Scope & Metadata
                    col.Item().Border(1).BorderColor("#D0DCE8").Background("#F7FAFC").Padding(10).Column(meta =>
                    {
                        meta.Spacing(4);
                        meta.Item().Text(L(isHindi, isBilingual, "REPORT SCOPE & ACCOUNT METADATA", "रिपोर्ट विवरण एवं खाता जानकारी"))
                            .FontSize(8).Bold().FontColor("#0E5A68");

                        meta.Item().Text($"{L(isHindi, isBilingual, "Account", "खाता")}: {model.OwnerLabel}");
                        meta.Item().Text($"{L(isHindi, isBilingual, "Merchant", "विक्रेता")}: {model.MerchantName ?? L(isHindi, isBilingual, "Not specified", "निर्दिष्ट नहीं")}");
                        meta.Item().Text($"{L(isHindi, isBilingual, "Storefront URL", "वेबसाइट URL")}: {model.PageUrl ?? L(isHindi, isBilingual, "Not specified", "निर्दिष्ट नहीं")}");
                        meta.Item().Text(
                            $"{L(isHindi, isBilingual, "Applied Filters", "लागू फ़िल्टर")}: " +
                            $"Status={model.AppliedReviewStatusFilter ?? L(isHindi, isBilingual, "All", "सभी")}, " +
                            $"Severity={model.AppliedSeverityFilter ?? L(isHindi, isBilingual, "All", "सभी")}");

                        if ((isHindi || isBilingual) && !SupportsDevanagariFont)
                        {
                            meta.Item().PaddingTop(2).Text(
                                "Note: No dedicated Devanagari font file was found on host; Unicode text fell back to PDF viewer font substitution.")
                                .FontSize(8).FontColor("#9A5B00");
                        }
                    });

                    // Summary Metrics Row
                    col.Item().Row(metrics =>
                    {
                        metrics.Spacing(8);
                        AddMetricCard(metrics.RelativeItem(), L(isHindi, isBilingual, "Included Evidence", "शामिल साक्ष्य"),
                            $"{model.IncludedRecordsCount} / {model.TotalOwnerSavedRecords}");
                        AddMetricCard(metrics.RelativeItem(), L(isHindi, isBilingual, "High Severity", "उच्च गंभीरता"),
                            model.HighSeverityCount.ToString(CultureInfo.InvariantCulture));
                        AddMetricCard(metrics.RelativeItem(), L(isHindi, isBilingual, "Medium Severity", "मध्यम गंभीरता"),
                            model.MediumSeverityCount.ToString(CultureInfo.InvariantCulture));
                        AddMetricCard(metrics.RelativeItem(), L(isHindi, isBilingual, "Low Severity", "निम्न गंभीरता"),
                            model.LowSeverityCount.ToString(CultureInfo.InvariantCulture));
                    });

                    // Decision Clarity Score Section (explicitly distinguish evaluated vs unevaluated)
                    col.Item().Border(1).BorderColor("#BBD6DE").Background("#F1F9FA").Padding(10).Column(clarityBox =>
                    {
                        clarityBox.Spacing(4);
                        clarityBox.Item().Text(L(isHindi, isBilingual, "ETHICAL MIRROR · DECISION CLARITY SCORE", "एथिकल मिरर · निर्णय स्पष्टता स्कोर"))
                            .FontSize(8).Bold().FontColor("#0E5A68");

                        if (model.ClarityAssessment is { } clarity)
                        {
                            clarityBox.Item().Text(
                                $"{L(isHindi, isBilingual, "Score", "स्कोर")}: {clarity.DecisionClarityScore} / {clarity.MaxPossibleScore} ({clarity.ClarityBand}) · " +
                                $"{L(isHindi, isBilingual, "Criteria Verified", "सत्यापित मानदंड")}: {clarity.VerifiedCoveragePercent}% · " +
                                $"{L(isHindi, isBilingual, "Linked Host Evidence", "जुड़े साक्ष्य")}: {clarity.LinkedEvidenceCount}")
                                .Bold();

                            clarityBox.Item().Text(clarity.Summary).FontSize(9).FontColor("#334155");

                            foreach (var criterion in clarity.CriteriaBreakdown)
                            {
                                clarityBox.Item().Text(
                                    $"• {criterion.Label}: {criterion.Status} ({criterion.EarnedPoints}/{criterion.Weight} pts)" +
                                    (string.IsNullOrWhiteSpace(criterion.EvidenceNote) ? string.Empty : $" — Note: {criterion.EvidenceNote}"))
                                    .FontSize(8.5f).FontColor("#1E293B");
                            }
                        }
                        else
                        {
                            clarityBox.Item().Text(L(
                                isHindi,
                                isBilingual,
                                "Status: Not Evaluated (Unevaluated). No Ethical Mirror criteria assessment was submitted for this report; NAZARIX does not fabricate a Decision Clarity Score from saved findings alone.",
                                "स्थिति: अमूल्यांकित। इस रिपोर्ट के लिए कोई एथिकल मिरर मानदंड मूल्यांकन नहीं चलाया गया है; NAZARIX बिना सत्यापन के कोई कृत्रिम स्कोर नहीं बनाता।"))
                                .FontSize(9).FontColor("#64748B");
                        }
                    });

                    // Evidence Details
                    col.Item().PaddingTop(4).Text(L(isHindi, isBilingual, "SAVED EVIDENCE RECORDS", "सहेजे गए साक्ष्य विवरण"))
                        .FontSize(10).Bold().FontColor("#0F172A");

                    for (var i = 0; i < model.Records.Count; i++)
                    {
                        var record = model.Records[i];
                        col.Item().ShowEntire().Border(1).BorderColor("#CBD5E1").Padding(10).Column(card =>
                        {
                            card.Spacing(4);
                            card.Item().Row(head =>
                            {
                                head.RelativeItem().Text($"#{i + 1} · {record.Category}")
                                    .FontSize(11).Bold().FontColor("#0F172A");
                                head.ConstantItem(170).AlignRight().Text($"{record.Severity} · {record.ReviewStatus}")
                                    .FontSize(9).Bold().FontColor(record.Severity == "High" ? "#991B1B" : "#1E293B");
                            });

                            card.Item().Text(
                                $"Rule ID: {record.RuleId}  |  Evidence ID: {record.EvidenceId}  |  " +
                                $"{L(isHindi, isBilingual, "Saved UTC", "सहेजा गया (UTC)")}: {record.SavedAtUtc.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture)}")
                                .FontSize(8.5f).FontColor("#475569");

                            card.Item().Text(
                                $"{L(isHindi, isBilingual, "Source URL", "स्रोत URL")}: {record.PageUrl ?? L(isHindi, isBilingual, "Not provided", "उपलब्ध नहीं")}")
                                .FontSize(8.5f).FontColor("#475569");

                            card.Item().Background("#F8FAFC").BorderLeft(3).BorderColor("#0EA5A4").Padding(6)
                                .Text($"{L(isHindi, isBilingual, "Captured Phrase", "चिह्नित अंश")}: \"{record.Evidence}\"")
                                .FontSize(9.5f).Bold();

                            if (!string.IsNullOrWhiteSpace(record.Context))
                            {
                                card.Item().Text($"{L(isHindi, isBilingual, "Context", "संदर्भ")}: {record.Context}")
                                    .FontSize(9).FontColor("#334155");
                            }

                            card.Item().Text($"{L(isHindi, isBilingual, "Explanation", "व्याख्या")}: {record.Explanation}")
                                .FontSize(9);

                            card.Item().Text($"{L(isHindi, isBilingual, "Recommendation", "सुझाव")}: {record.Recommendation}")
                                .FontSize(9).FontColor("#0F5132");
                        });
                    }

                    // Integrity Disclaimer
                    col.Item().Border(1).BorderColor("#E2E8F0").Background("#F8FAFC").Padding(8)
                        .Text($"{L(isHindi, isBilingual, "Disclaimer", "अस्वीकरण")}: {model.Disclaimer}")
                        .FontSize(8.5f).FontColor("#475569");
                });

                page.Footer().Row(footer =>
                {
                    footer.RelativeItem().Text("NAZARIX · Detect · Explain · Compare · Protect")
                        .FontSize(8).FontColor("#64748B");
                    footer.ConstantItem(100).AlignRight().Text(x =>
                    {
                        x.Span("Page ").FontSize(8).FontColor("#64748B");
                        x.CurrentPageNumber().FontSize(8).FontColor("#64748B");
                        x.Span(" / ").FontSize(8).FontColor("#64748B");
                        x.TotalPages().FontSize(8).FontColor("#64748B");
                    });
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void AddMetricCard(IContainer container, string label, string value)
    {
        container.Border(1).BorderColor("#CBD5E1").Background("#FFFFFF").Padding(8).Column(c =>
        {
            c.Item().Text(label).FontSize(8).FontColor("#475569");
            c.Item().PaddingTop(2).Text(value).FontSize(13).Bold().FontColor("#0F172A");
        });
    }

    private static TextStyle BuildBaseTextStyle(string language)
    {
        var style = TextStyle.Default.FontSize(9.5f).FontColor("#0F172A");
        if (RegisteredHindiFontFamily is not null)
        {
            style = string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase)
                ? style.FontFamily(RegisteredHindiFontFamily, "Lato")
                : style.FontFamily("Lato", RegisteredHindiFontFamily);
        }
        else
        {
            style = style.FontFamily("Lato");
        }

        return style;
    }

    private static string L(bool isHindi, bool isBilingual, string en, string hi)
    {
        if (isBilingual)
            return $"{en} / {hi}";

        return isHindi ? hi : en;
    }

    private static string? TryRegisterDevanagariFont()
    {
        foreach (var path in DevanagariFontCandidatePaths)
        {
            if (!File.Exists(path))
                continue;

            try
            {
                using var stream = File.OpenRead(path);
                FontManager.RegisterFontFromStream(stream);

                if (path.Contains("Kohinoor", StringComparison.OrdinalIgnoreCase))
                    return "Kohinoor Devanagari";
                if (path.Contains("Devanagari Sangam MN", StringComparison.OrdinalIgnoreCase))
                    return "Devanagari Sangam MN";
                if (path.Contains("DevanagariMT", StringComparison.OrdinalIgnoreCase))
                    return "Devanagari MT";
                if (path.Contains("Arial Unicode", StringComparison.OrdinalIgnoreCase))
                    return "Arial Unicode MS";
                if (path.Contains("NotoSansDevanagari", StringComparison.OrdinalIgnoreCase))
                    return "Noto Sans Devanagari";
            }
            catch
            {
                // Try the next candidate font file cleanly.
            }
        }

        return null;
    }
}
