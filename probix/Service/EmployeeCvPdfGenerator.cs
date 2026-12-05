using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProBix.Service
{
    public class EmployeeCvEducationRow
    {
        public string Level { get; set; } = "";
        public string? Board { get; set; }
        public string? MajorOrGroup { get; set; }
        public string InstituteName { get; set; } = "";
        public string? YearOfPassing { get; set; }
        public string? Result { get; set; }
    }

    public class EmployeeCvExperienceRow
    {
        public string CompanyName { get; set; } = "";
        public string? Designation { get; set; }
        public string? JoiningDate { get; set; }
        public string? RetirementDate { get; set; }
        public bool IsVerified { get; set; }
    }

    public class EmployeeCvData
    {
        public string Name { get; set; } = "";
        public string? EmployeeId { get; set; }
        public string? Designation { get; set; }
        public string? Department { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? AlternativePhone { get; set; }
        public byte[]? PhotoBytes { get; set; }

        public string? Dob { get; set; }
        public string? Gender { get; set; }
        public string? Religion { get; set; }
        public string? MaritalStatus { get; set; }
        public string? BloodGroup { get; set; }
        public string? NationalId { get; set; }
        public string? EmergencyContact { get; set; }

        public string? FatherName { get; set; }
        public string? FatherPhone { get; set; }
        public string? FatherNid { get; set; }
        public string? MotherName { get; set; }
        public string? MotherPhone { get; set; }
        public string? MotherNid { get; set; }

        public string? PresentAddress { get; set; }
        public string? PermanentAddress { get; set; }

        public List<EmployeeCvEducationRow> Education { get; set; } = new();
        public List<EmployeeCvExperienceRow> Experience { get; set; } = new();
    }

    /// <summary>
    /// Generates a modern, single-column employee CV as a PDF for HR to download.
    /// Follows the same QuestPDF conventions as AttendancePdfGenerator.
    /// </summary>
    public class EmployeeCvPdfGenerator
    {
        private const string Accent = "#10b981";
        private const string AccentDark = "#059669";
        private const string Ink = "#1e293b";
        private const string Muted = "#64748b";
        private const string Divider = "#e2e8f0";
        private const string PanelBg = "#f8fafc";

        public EmployeeCvPdfGenerator()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GeneratePdf(EmployeeCvData data)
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

        private void ComposeHeader(IContainer container, EmployeeCvData data)
        {
            container.Background(Ink).Padding(24).Row(row =>
            {
                if (data.PhotoBytes is { Length: > 0 })
                {
                    row.ConstantItem(72).Height(72).Border(2).BorderColor(Accent).Padding(2).Image(data.PhotoBytes).FitArea();
                    row.ConstantItem(16);
                }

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
                        Piece(data.Email, "Email");
                        Piece(data.Phone, "Phone");
                    });
                });
            });
        }

        private void ComposeContent(IContainer container, EmployeeCvData data)
        {
            container.Column(column =>
            {
                column.Spacing(14);

                column.Item().Element(x => Section(x, "Personal Details", personal =>
                {
                    personal.Grid(new (string, string?)[]
                    {
                        ("Date of Birth", data.Dob),
                        ("Gender", data.Gender),
                        ("Religion", data.Religion),
                        ("Marital Status", data.MaritalStatus),
                        ("Blood Group", data.BloodGroup),
                        ("National ID", data.NationalId),
                        ("Alternative Phone", data.AlternativePhone),
                        ("Emergency Contact", data.EmergencyContact)
                    });
                }));

                column.Item().Element(x => Section(x, "Family Information", family =>
                {
                    family.Grid(new (string, string?)[]
                    {
                        ("Father's Name", data.FatherName),
                        ("Father's Phone", data.FatherPhone),
                        ("Father's NID", data.FatherNid),
                        ("Mother's Name", data.MotherName),
                        ("Mother's Phone", data.MotherPhone),
                        ("Mother's NID", data.MotherNid)
                    });
                }));

                column.Item().Element(x => Section(x, "Address", address =>
                {
                    address.Grid(new (string, string?)[] { ("Present Address", data.PresentAddress), ("Permanent Address", data.PermanentAddress) });
                }));

                if (data.Education.Count > 0)
                {
                    column.Item().Element(x => Section(x, "Education", edu => ComposeEducationTable(edu, data.Education)));
                }

                if (data.Experience.Count > 0)
                {
                    column.Item().Element(x => Section(x, "Work Experience", exp => ComposeExperienceTable(exp, data.Experience)));
                }
            });
        }

        /// <summary>A section title with an accent bar, followed by its content — the repeating visual unit of the CV.</summary>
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

        private void ComposeEducationTable(IContainer container, List<EmployeeCvEducationRow> rows)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2.5f);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2.5f);
                    columns.RelativeColumn(1.3f);
                    columns.RelativeColumn(1.8f);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Level");
                    header.Cell().Element(HeaderCell).Text("Institute");
                    header.Cell().Element(HeaderCell).Text("Board / Major");
                    header.Cell().Element(HeaderCell).Text("Year");
                    header.Cell().Element(HeaderCell).Text("Result");
                });

                foreach (var r in rows)
                {
                    table.Cell().Element(BodyCell).Text(r.Level);
                    table.Cell().Element(BodyCell).Text(r.InstituteName);
                    table.Cell().Element(BodyCell).Text(string.Join(" / ", new[] { r.Board, r.MajorOrGroup }.Where(s => !string.IsNullOrWhiteSpace(s))));
                    table.Cell().Element(BodyCell).Text(r.YearOfPassing ?? "-");
                    table.Cell().Element(BodyCell).Text(r.Result ?? "-");
                }
            });
        }

        private void ComposeExperienceTable(IContainer container, List<EmployeeCvExperienceRow> rows)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2.5f);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1.5f);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Company");
                    header.Cell().Element(HeaderCell).Text("Designation");
                    header.Cell().Element(HeaderCell).Text("Joined");
                    header.Cell().Element(HeaderCell).Text("Left");
                    header.Cell().Element(HeaderCell).Text("Status");
                });

                foreach (var r in rows)
                {
                    table.Cell().Element(BodyCell).Text(r.CompanyName);
                    table.Cell().Element(BodyCell).Text(r.Designation ?? "-");
                    table.Cell().Element(BodyCell).Text(r.JoiningDate ?? "-");
                    table.Cell().Element(BodyCell).Text(r.RetirementDate ?? "-");
                    table.Cell().Element(BodyCell).Text(r.IsVerified ? "Verified" : "Pending").FontColor(r.IsVerified ? Accent : "#f59e0b").SemiBold();
                }
            });
        }

        private static IContainer HeaderCell(IContainer container) =>
            container.Background(PanelBg).PaddingVertical(6).PaddingHorizontal(6).BorderBottom(1).BorderColor(Accent)
                .DefaultTextStyle(x => x.FontSize(8.5f).Bold().FontColor(Ink));

        private static IContainer BodyCell(IContainer container) =>
            container.PaddingVertical(6).PaddingHorizontal(6).BorderBottom(1).BorderColor(Divider)
                .DefaultTextStyle(x => x.FontSize(8.5f).FontColor(Ink));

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

    /// <summary>Small helper so section bodies can lay out "Label: Value" pairs in a responsive-ish 2-column grid.</summary>
    internal static class EmployeeCvGridExtensions
    {
        public static void Grid(this IContainer container, (string Label, string? Value)[] pairs)
        {
            var visible = pairs.Where(p => !string.IsNullOrWhiteSpace(p.Value)).ToArray();
            if (visible.Length == 0)
            {
                container.Text("Not provided.").FontSize(8.5f).Italic().FontColor("#94a3b8");
                return;
            }

            container.Column(column =>
            {
                column.Spacing(6);
                for (var i = 0; i < visible.Length; i += 2)
                {
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Element(x => GridCell(x, visible[i].Label, visible[i].Value));
                        if (i + 1 < visible.Length)
                            row.RelativeItem().Element(x => GridCell(x, visible[i + 1].Label, visible[i + 1].Value));
                        else
                            row.RelativeItem();
                    });
                }
            });
        }

        private static void GridCell(IContainer container, string label, string? value)
        {
            container.PaddingRight(12).Column(col =>
            {
                col.Item().Text(label.ToUpperInvariant()).FontSize(7).FontColor("#94a3b8").SemiBold();
                col.Item().PaddingTop(1).Text(value ?? "-").FontSize(9.5f).FontColor("#1e293b");
            });
        }
    }
}
