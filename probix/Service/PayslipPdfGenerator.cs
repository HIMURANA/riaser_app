using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProBix.Service
{
    public class PayslipLineData
    {
        public string Label { get; set; } = "";
        public decimal Amount { get; set; }
    }

    public class PayslipPdfData
    {
        public string Name { get; set; } = "";
        public string? EmployeeId { get; set; }
        public string? Designation { get; set; }
        public string? Department { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal PresentDays { get; set; }
        public decimal AbsentDays { get; set; }
        public int LateCount { get; set; }
        public List<PayslipLineData> Earnings { get; set; } = new();
        public List<PayslipLineData> Deductions { get; set; } = new();
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
    }

    /// <summary>
    /// Generates a modern payslip PDF, following the same QuestPDF composition style as
    /// EmployeeCvPdfGenerator (header band, accent-bar sections, itemized tables, footer).
    /// </summary>
    public class PayslipPdfGenerator
    {
        private const string Accent = "#10b981";
        private const string AccentDark = "#059669";
        private const string Ink = "#1e293b";
        private const string Muted = "#64748b";
        private const string Divider = "#e2e8f0";
        private const string PanelBg = "#f8fafc";
        private const string DeductionColor = "#dc2626";

        public PayslipPdfGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GeneratePdf(PayslipPdfData data)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(0);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Ink).FontFamily(Fonts.Arial));

                    page.Header().Element(x => ComposeHeader(x, data));
                    page.Content().PaddingHorizontal(32).PaddingTop(16).PaddingBottom(8).Element(x => ComposeContent(x, data));
                    page.Footer().PaddingHorizontal(32).PaddingBottom(10).Element(ComposeFooter);
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, PayslipPdfData data)
        {
            var monthName = new DateTime(data.Year, data.Month, 1).ToString("MMMM yyyy");

            container.Background(Ink).Padding(24).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(data.Name).FontSize(22).Bold().FontColor(Colors.White);
                    col.Item().PaddingTop(2).Text(string.Join("  ·  ", new[] { data.Designation, data.Department }.Where(s => !string.IsNullOrWhiteSpace(s))))
                        .FontSize(11).FontColor(Accent);

                    col.Item().PaddingTop(8).Row(contact =>
                    {
                        void Piece(string? value, string label)
                        {
                            if (string.IsNullOrWhiteSpace(value)) return;
                            contact.AutoItem().PaddingRight(16).Text($"{label}: {value}").FontSize(8.5f).FontColor(Colors.Grey.Lighten2);
                        }

                        Piece(data.EmployeeId, "ID");
                    });
                });

                row.ConstantItem(160).Column(col =>
                {
                    col.Item().AlignRight().Text("PAYSLIP").FontSize(14).Bold().FontColor(Colors.White);
                    col.Item().AlignRight().PaddingTop(2).Text(monthName).FontSize(11).FontColor(Colors.Grey.Lighten2);
                });
            });
        }

        private void ComposeContent(IContainer container, PayslipPdfData data)
        {
            container.Column(column =>
            {
                column.Spacing(14);

                column.Item().Background(PanelBg).Padding(14).Row(row =>
                {
                    void Stat(string label, string value)
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(label.ToUpperInvariant()).FontSize(7).FontColor("#94a3b8").SemiBold();
                            c.Item().PaddingTop(1).Text(value).FontSize(11).Bold().FontColor(Ink);
                        });
                    }

                    Stat("Gross Salary", data.GrossSalary.ToString("N2"));
                    Stat("Present Days", data.PresentDays.ToString("N1"));
                    Stat("Absent Days", data.AbsentDays.ToString("N1"));
                    Stat("Late Count", data.LateCount.ToString());
                });

                column.Item().Row(row =>
                {
                    row.RelativeItem().Element(x => Section(x, "Earnings", body => ComposeLineTable(body, data.Earnings, Accent)));
                    row.ConstantItem(16);
                    row.RelativeItem().Element(x => Section(x, "Deductions", body => ComposeLineTable(body, data.Deductions, DeductionColor)));
                });

                column.Item().Background(Ink).Padding(16).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("NET PAY").FontSize(10).FontColor(Colors.Grey.Lighten2).SemiBold();
                        c.Item().PaddingTop(2).Text($"{data.TotalEarnings:N2}  −  {data.TotalDeductions:N2}").FontSize(8.5f).FontColor(Colors.Grey.Lighten3);
                    });
                    row.ConstantItem(140).AlignRight().Text(data.NetPay.ToString("N2")).FontSize(20).Bold().FontColor(Colors.White);
                });
            });
        }

        private void Section(IContainer container, string title, Action<IContainer> content)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.ConstantItem(4).Height(14).Background(Accent);
                    row.ConstantItem(8);
                    row.AutoItem().Text(title.ToUpperInvariant()).FontSize(11).Bold().FontColor(AccentDark);
                });
                column.Item().PaddingTop(8).Element(content);
            });
        }

        private void ComposeLineTable(IContainer container, List<PayslipLineData> lines, string amountColor)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1.5f);
                });

                foreach (var line in lines)
                {
                    table.Cell().Element(BodyCell).Text(line.Label);
                    table.Cell().Element(BodyCell).AlignRight().Text(line.Amount.ToString("N2")).FontColor(amountColor);
                }

                if (lines.Count == 0)
                {
                    table.Cell().ColumnSpan(2).Element(BodyCell).Text("None").Italic().FontColor(Muted);
                }
            });
        }

        private static IContainer BodyCell(IContainer container) =>
            container.PaddingVertical(6).PaddingHorizontal(4).BorderBottom(1).BorderColor(Divider)
                .DefaultTextStyle(x => x.FontSize(9).FontColor(Ink));

        private void ComposeFooter(IContainer container)
        {
            container.BorderTop(1).BorderColor(Divider).PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text($"Generated on {DateTime.Now:dd MMM yyyy, hh:mm tt} — Confidential, HR use only.")
                    .FontSize(7.5f).FontColor(Muted);

                row.AutoItem().Text(x =>
                {
                    x.DefaultTextStyle(y => y.FontSize(7.5f).FontColor(Muted));
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        }
    }
}
