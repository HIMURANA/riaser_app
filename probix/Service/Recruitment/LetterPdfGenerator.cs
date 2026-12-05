using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProBix.Service.Recruitment
{
    public class LetterPdfData
    {
        public string Title { get; set; } = "";
        public string CompanyName { get; set; } = "";
        public string? CompanyAddress { get; set; }
        public string ReferenceNo { get; set; } = "";
        public string DateText { get; set; } = "";
        public string CandidateName { get; set; } = "";
        public string Body { get; set; } = "";
        public string? SignatoryName { get; set; }
        public string? SignatoryTitle { get; set; }
    }

    /// Plain, professional offer / appointment letter on A4 (company header, reference and date, the text,
    /// signature block and a candidate acceptance section). Same QuestPDF setup as the payslip generator.
    public class LetterPdfGenerator
    {
        private const string Accent = "#0f766e";
        private const string Ink = "#1e293b";
        private const string Muted = "#64748b";
        private const string Divider = "#cbd5e1";

        public LetterPdfGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GeneratePdf(LetterPdfData d)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(48);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10.5f).FontColor(Ink).FontFamily(Fonts.Arial).LineHeight(1.4f));

                    page.Header().Column(col =>
                    {
                        col.Item().Text(string.IsNullOrWhiteSpace(d.CompanyName) ? "Company" : d.CompanyName).FontSize(19).Bold().FontColor(Accent);
                        if (!string.IsNullOrWhiteSpace(d.CompanyAddress))
                            col.Item().PaddingTop(2).Text(d.CompanyAddress).FontSize(9).FontColor(Muted);
                        col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Divider);
                    });

                    page.Content().PaddingTop(18).Column(col => Compose(col, d));

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
                        t.Span($"{d.ReferenceNo}  ·  Page ");
                        t.CurrentPageNumber();
                        t.Span(" of ");
                        t.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private static void Compose(ColumnDescriptor col, LetterPdfData d)
        {
            col.Spacing(7);

            col.Item().Row(row =>
            {
                row.RelativeItem().Text($"Ref: {d.ReferenceNo}").FontColor(Muted);
                row.RelativeItem().AlignRight().Text(d.DateText).FontColor(Muted);
            });

            col.Item().PaddingTop(8).Text(d.Title).FontSize(16).Bold();
            col.Item().Text(d.CandidateName).Bold();

            // Body: blank line = paragraph gap, "- " lines = bullets.
            foreach (var raw in d.Body.Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.Length == 0)
                {
                    col.Item().Height(4);
                }
                else if (line.StartsWith("- ") || line.StartsWith("• "))
                {
                    col.Item().PaddingLeft(14).Row(row =>
                    {
                        row.ConstantItem(12).Text("•");
                        row.RelativeItem().Text(line[2..]);
                    });
                }
                else
                {
                    col.Item().Text(line);
                }
            }

            // Signature
            col.Item().PaddingTop(18).ShowEntire().Column(sig =>
            {
                sig.Item().Text("Yours sincerely,");
                sig.Item().Height(38);
                sig.Item().Text(string.IsNullOrWhiteSpace(d.SignatoryName) ? "Human Resources" : d.SignatoryName).Bold();
                if (!string.IsNullOrWhiteSpace(d.SignatoryTitle)) sig.Item().Text(d.SignatoryTitle).FontColor(Muted);
                sig.Item().Text(string.IsNullOrWhiteSpace(d.CompanyName) ? "" : d.CompanyName).FontColor(Muted);
            });

            // Candidate acceptance
            col.Item().PaddingTop(20).ShowEntire().Border(0.8f).BorderColor(Divider).Padding(12).Column(acc =>
            {
                acc.Spacing(10);
                acc.Item().Text("Acceptance").Bold();
                acc.Item().Text($"I, {d.CandidateName}, have read and accept the terms set out in this letter.");
                acc.Item().Row(r =>
                {
                    r.ConstantItem(60).Text("Signature:").FontColor(Muted);
                    r.RelativeItem().BorderBottom(0.7f).BorderColor(Muted).Height(16);
                    r.ConstantItem(24);
                    r.ConstantItem(34).Text("Date:").FontColor(Muted);
                    r.ConstantItem(110).BorderBottom(0.7f).BorderColor(Muted).Height(16);
                });
            });
        }
    }
}
