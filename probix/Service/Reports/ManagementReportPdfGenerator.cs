using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace ProBix.Service.Reports
{
    /// <summary>
    /// Lays a <see cref="ManagementReportData"/> out as an A4 landscape PDF: title block, headline tiles and "needs attention" box on the
    /// first page, then one section per area (tiles, highlights, tables with repeating headers and zebra rows).
    /// Landscape because several tables (scorecard, sales team) have a dozen columns.
    /// </summary>
    public class ManagementReportPdfGenerator
    {
        private const string Ink = "#0F172A", Muted = "#64748B", Line = "#E2E8F0", Zebra = "#F8FAFC", Brand = "#1E3A5F", Accent = "#2563EB";
        private const string Good = "#15803D", GoodBg = "#DCFCE7", Warn = "#B45309", WarnBg = "#FEF3C7", Bad = "#B91C1C", BadBg = "#FEE2E2", NeutralBg = "#EFF6FF";

        public ManagementReportPdfGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            // A Bangla employee name must not make the whole report fail; the fallback fonts below render it where installed.
            QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;
        }

        /// <param name="includeSummary">False for a single-module PDF: the executive summary page is left out.</param>
        public byte[] Generate(ManagementReportData data, bool includeSummary = true) => Build(data, includeSummary).GeneratePdf();

        /// <summary>The document itself, so tests can render pages to images.</summary>
        public IDocument Build(ManagementReportData data, bool includeSummary = true)
        {
            var sections = data.Sections.Where(s => includeSummary || s.Key != ReportSections.Summary).ToList();
            var title = includeSummary || sections.Count != 1 ? "Management Report" : sections[0].Title + " Report";

            return Document.Create(doc =>
            {
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(28, Unit.Point);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(9).FontColor(Ink).FontFamily(Fonts.Arial));

                    page.Header().Element(h => ComposeHeader(h, data, title));
                    page.Content().Element(c => ComposeContent(c, data, sections, title));
                    page.Footer().Element(f => ComposeFooter(f, data));
                });
            });
        }

        private static void ComposeHeader(IContainer c, ManagementReportData d, string title)
        {
            c.PaddingBottom(8).BorderBottom(1).BorderColor(Line).Row(r =>
            {
                r.RelativeItem().Text(t =>
                {
                    t.Span(d.CompanyName).Bold().FontSize(11).FontColor(Brand);
                    t.Span("   " + title).FontSize(9).FontColor(Muted);
                });
                r.ConstantItem(380).AlignRight().Text(d.PeriodLabel + "  |  " + d.BranchName).FontSize(8.5f).FontColor(Muted);
            });
        }

        private static void ComposeFooter(IContainer c, ManagementReportData d)
        {
            c.PaddingTop(6).BorderTop(1).BorderColor(Line).Row(r =>
            {
                r.RelativeItem().Text("Generated " + d.GeneratedAt.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture) + ". Confidential - for management use only.").FontSize(7.5f).FontColor(Muted);
                r.ConstantItem(100).AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Muted));
                    t.Span("Page "); t.CurrentPageNumber(); t.Span(" of "); t.TotalPages();
                });
            });
        }

        private static void ComposeContent(IContainer c, ManagementReportData d, List<ReportSection> sections, string title)
        {
            c.Column(col =>
            {
                col.Spacing(6);
                col.Item().Element(x => ComposeTitleBlock(x, d, title));

                for (var i = 0; i < sections.Count; i++)
                {
                    if (i > 0) col.Item().PageBreak();
                    var s = sections[i];
                    col.Item().Element(x => ComposeSection(x, s));
                }

                if (sections.Count == 0) col.Item().Text("No data to show.").FontColor(Muted);
            });
        }

        private static void ComposeTitleBlock(IContainer c, ManagementReportData d, string title)
        {
            c.Background(Brand).Padding(14).Column(col =>
            {
                col.Item().Text(title).Bold().FontSize(20).FontColor(Colors.White);
                col.Item().PaddingTop(2).Text(d.PeriodLabel).FontSize(11).FontColor("#BFDBFE");
                col.Item().PaddingTop(4).Text($"{d.CompanyName}  |  {d.BranchName}  |  {d.From:dd MMM yyyy}" + (d.From == d.To ? "" : $" to {d.To:dd MMM yyyy}")).FontSize(8.5f).FontColor("#DBEAFE");
            });
        }

        private static void ComposeSection(IContainer c, ReportSection s)
        {
            c.Column(col =>
            {
                col.Spacing(6);
                col.Item().PaddingTop(6).BorderLeft(4).BorderColor(Accent).PaddingLeft(8).Text(s.Title).Bold().FontSize(15).FontColor(Brand);
                if (!string.IsNullOrWhiteSpace(s.Intro)) col.Item().Text(s.Intro).FontSize(8.5f).FontColor(Muted);

                if (s.Tiles.Count > 0) col.Item().Element(x => ComposeTiles(x, s.Tiles));
                if (s.Highlights.Count > 0) col.Item().Element(x => ComposeHighlights(x, s));

                foreach (var t in s.Tables) col.Item().Element(x => ComposeTable(x, t));

                foreach (var n in s.Notes) col.Item().Text("Note: " + n).FontSize(7.5f).Italic().FontColor(Muted);
            });
        }

        private static void ComposeTiles(IContainer c, List<ReportTile> tiles)
        {
            var perRow = tiles.Count <= 5 ? tiles.Count : tiles.Count == 6 ? 3 : tiles.Count <= 8 ? 4 : 5;
            c.Column(col =>
            {
                col.Spacing(8);
                foreach (var chunk in tiles.Chunk(perRow))
                    col.Item().Row(r =>
                    {
                        r.Spacing(8);
                        foreach (var t in chunk) r.RelativeItem().Element(x => ComposeTile(x, t));
                        for (var i = chunk.Length; i < perRow; i++) r.RelativeItem();
                    });
            });
        }

        private static void ComposeTile(IContainer c, ReportTile t)
        {
            var (bg, fg) = t.Tone switch { "good" => (GoodBg, Good), "warn" => (WarnBg, Warn), "bad" => (BadBg, Bad), _ => (NeutralBg, Brand) };
            c.Background(bg).Padding(9).Column(col =>
            {
                col.Item().Text(t.Label.ToUpperInvariant()).FontSize(7).Bold().FontColor(Muted);
                col.Item().PaddingTop(2).Text(t.Value).FontSize(15).Bold().FontColor(fg);
                if (!string.IsNullOrWhiteSpace(t.Note)) col.Item().PaddingTop(1).Text(t.Note).FontSize(7.5f).FontColor(Muted);
            });
        }

        private static void ComposeHighlights(IContainer c, ReportSection s)
        {
            c.Background("#FFFBEB").Border(1).BorderColor("#FDE68A").Padding(9).Column(col =>
            {
                col.Item().Text(s.Key == ReportSections.Summary ? "Highlights and items needing attention" : "Key points").Bold().FontSize(9.5f).FontColor(Warn);
                foreach (var h in s.Highlights)
                    col.Item().PaddingTop(2).Row(r =>
                    {
                        r.ConstantItem(10).Text("-").FontColor(Warn);
                        r.RelativeItem().Text(h).FontSize(8.5f);
                    });
            });
        }

        private static void ComposeTable(IContainer c, ReportTable t)
        {
            c.Column(col =>
            {
                col.Item().EnsureSpace(110).PaddingTop(8).Text(t.Title).Bold().FontSize(10.5f).FontColor(Brand);
                if (!string.IsNullOrWhiteSpace(t.Note)) col.Item().Text(t.Note).FontSize(7.5f).Italic().FontColor(Muted);

                if (t.Rows.Count == 0)
                {
                    col.Item().PaddingTop(2).Text("No data for this period.").FontSize(8.5f).FontColor(Muted);
                    return;
                }

                var n = t.Columns.Length;
                col.Item().PaddingTop(3).Table(table =>
                {
                    table.ColumnsDefinition(cd =>
                    {
                        for (var i = 0; i < n; i++) cd.RelativeColumn(i < t.TextColumns ? 1.8f : 1f);
                    });

                    table.Header(h =>
                    {
                        for (var i = 0; i < n; i++)
                        {
                            var right = i >= t.TextColumns;
                            h.Cell().Background(Brand).Padding(3).Element(x => Align(x, right)).Text(t.Columns[i]).FontSize(7.2f).Bold().FontColor(Colors.White);
                        }
                    });

                    for (var r = 0; r < t.Rows.Count; r++)
                    {
                        var row = t.Rows[r];
                        var bg = r % 2 == 1 ? Zebra : "#FFFFFF";
                        for (var i = 0; i < n; i++)
                        {
                            var text = i < row.Length ? row[i] : "-";
                            var right = i >= t.TextColumns;
                            var cell = table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Line).Padding(3.5f).Element(x => Align(x, right));
                            var desc = cell.Text(text).FontSize(7.8f).FontColor(CellColor(text));
                            if (IsStatus(text)) desc.Bold();
                        }
                    }

                    if (t.Totals != null)
                        for (var i = 0; i < n; i++)
                        {
                            var text = i < t.Totals.Length ? t.Totals[i] : "";
                            table.Cell().Background("#E0E7FF").Padding(4).Element(x => Align(x, i >= t.TextColumns)).Text(text).FontSize(7.8f).Bold().FontColor(Brand);
                        }
                });
            });
        }

        private static IContainer Align(IContainer c, bool right) => right ? c.AlignRight() : c.AlignLeft();

        private static bool IsStatus(string s) => s is "Absent" or "Late" or "On time" or "On leave";

        private static string CellColor(string s) => s switch
        {
            "Absent" => Bad,
            "Late" => Warn,
            "On time" => Good,
            "On leave" => Accent,
            _ => Ink
        };
    }
}
