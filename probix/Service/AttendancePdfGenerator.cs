using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;

namespace ProBix.Service
{
    public class AttendanceReportData
    {
        public string CompanyName { get; set; } = "ProBix";
        public string? CompanyLogoUrl { get; set; }
        public DateTime ReportDate { get; set; } = DateTime.Now;
        public int TotalEmployees { get; set; }
        public int OnTime { get; set; }
        public int Late { get; set; }
        public int Absent { get; set; }
        public int OnLeave { get; set; }
        public List<AttendanceReportRow> Rows { get; set; } = new();
    }

    public class AttendanceReportRow
    {
        public string Name { get; set; } = "";
        public string? EmployeeId { get; set; }
        public string Designation { get; set; } = "";
        public string Branch { get; set; } = "";
        public string? PunchIn { get; set; }
        public string? PunchOut { get; set; }
        public string Status { get; set; } = "Absent"; // "On Time", "Late", "Absent"
    }

    public class AttendancePdfGenerator
    {
        public AttendancePdfGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GeneratePdf(AttendanceReportData data)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(20, Unit.Point);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                    page.Header().Element(x => ComposeHeader(x, data));
                    page.Content().Element(x => ComposeContent(x, data));
                    page.Footer().Element(x => ComposeFooter(x, data));
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, AttendanceReportData data)
        {
            container.Background("#1e293b").Padding(10).Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text(data.CompanyName).FontSize(20).SemiBold().FontColor(Colors.White);
                    column.Item().Text($"Daily Attendance Report - {data.ReportDate:dd MMM yyyy}").FontSize(14).FontColor(Colors.White);
                });

                if (!string.IsNullOrEmpty(data.CompanyLogoUrl))
                {
                    try
                    {
                        using var client = new HttpClient();
                        var imageBytes = client.GetByteArrayAsync(data.CompanyLogoUrl).Result;
                        if (imageBytes != null && imageBytes.Length > 0)
                        {
                            row.ConstantItem(60).Height(60).Image(imageBytes);
                        }
                    }
                    catch
                    {
                        // Ignore image fetch errors
                    }
                }
            });
        }

        private void ComposeContent(IContainer container, AttendanceReportData data)
        {
            container.PaddingVertical(10).Column(column =>
            {
                // Summary cards
                column.Item().Row(row =>
                {
                    row.RelativeItem().Element(x => SummaryCard(x, "Total", data.TotalEmployees.ToString(), Colors.Blue.Darken2));
                    row.RelativeItem().Element(x => SummaryCard(x, "On Time", data.OnTime.ToString(), "#22c55e"));
                    row.RelativeItem().Element(x => SummaryCard(x, "Late", data.Late.ToString(), "#f59e0b"));
                    row.RelativeItem().Element(x => SummaryCard(x, "Absent", data.Absent.ToString(), "#ef4444"));
                    row.RelativeItem().Element(x => SummaryCard(x, "On Leave", data.OnLeave.ToString(), "#3b82f6"));
                });

                column.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                // Table
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("Name").SemiBold();
                        header.Cell().Element(CellStyle).Text("Emp ID").SemiBold();
                        header.Cell().Element(CellStyle).Text("Designation").SemiBold();
                        header.Cell().Element(CellStyle).Text("Branch").SemiBold();
                        header.Cell().Element(CellStyle).Text("Punch In").SemiBold();
                        header.Cell().Element(CellStyle).Text("Punch Out").SemiBold();
                        header.Cell().Element(CellStyle).Text("Status").SemiBold();

                        static IContainer CellStyle(IContainer container)
                        {
                            return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Black);
                        }
                    });

                    foreach (var rowData in data.Rows)
                    {
                        string statusColor = rowData.Status switch
                        {
                            "On Time" => "#22c55e",
                            "Late" => "#f59e0b",
                            "Absent" => "#ef4444",
                            "On Leave" => "#3b82f6",
                            _ => Colors.Black
                        };

                        table.Cell().Element(CellStyle).Text(rowData.Name);
                        table.Cell().Element(CellStyle).Text(rowData.EmployeeId ?? "-");
                        table.Cell().Element(CellStyle).Text(rowData.Designation ?? "-");
                        table.Cell().Element(CellStyle).Text(rowData.Branch ?? "-");
                        table.Cell().Element(CellStyle).Text(rowData.PunchIn ?? "-");
                        table.Cell().Element(CellStyle).Text(rowData.PunchOut ?? "-");
                        table.Cell().Element(CellStyle).Text(rowData.Status).FontColor(statusColor).SemiBold();

                        static IContainer CellStyle(IContainer container)
                        {
                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                        }
                    }
                });
            });
        }

        private void SummaryCard(IContainer container, string title, string value, string color)
        {
            container.Padding(5).Background(Colors.Grey.Lighten4).Border(1).BorderColor(color).Padding(5).Column(column =>
            {
                column.Item().AlignCenter().Text(title).FontSize(10).FontColor(color).SemiBold();
                column.Item().AlignCenter().Text(value).FontSize(16).FontColor(color).Bold();
            });
        }

        private void ComposeFooter(IContainer container, AttendanceReportData data)
        {
            container.AlignCenter().Text(x =>
            {
                x.Span("Page ");
                x.CurrentPageNumber();
                x.Span(" of ");
                x.TotalPages();
                x.Span($" | Generated at {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            });
        }
    }
}
