using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Admin CRUD for projects (content key `projects`) — the generic whole-record API; JSON lists are validated here.
    [Route("api/projects")]
    public class ProjectAdminController : CmsCrudController<Project>
    {
        private readonly AppDbContext _db;
        public ProjectAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { _db = db; }

        protected override string ContentKey => "projects";
        protected override IQueryable<Project> Order(IQueryable<Project> q) => q.OrderBy(x => x.SerialNo).ThenByDescending(x => x.Id);

        protected override async Task<string?> BeforeSaveAsync(Project e, bool isNew)
        {
            e.Slug = AreaHighlightAdminController.Slugify(string.IsNullOrWhiteSpace(e.Slug) ? e.TitleEn : e.Slug);
            if (e.Slug.Length == 0) return "A title or slug is required.";
            e.ProjectStatus = (e.ProjectStatus ?? "").Trim().ToLowerInvariant();
            if (!Project.Statuses.Contains(e.ProjectStatus)) return "Status must be upcoming, ongoing or completed.";
            if (await _db.Projects.AnyAsync(x => x.Slug == e.Slug && x.Id != e.Id)) return "Another project already uses this slug.";
            if (!string.IsNullOrWhiteSpace(e.ThemeColor) && !System.Text.RegularExpressions.Regex.IsMatch(e.ThemeColor.Trim(), "^#[0-9a-fA-F]{6}$")) return "Theme colour must look like #0b4d2e.";
            foreach (var (name, json) in new[] { ("Specs", e.SpecsJson), ("Distances", e.DistancesJson), ("Floor plans", e.FloorPlansJson), ("Gallery", e.GalleryJson), ("Highlights", e.HighlightsJson) })
            {
                if (string.IsNullOrWhiteSpace(json)) continue;
                try { System.Text.Json.JsonDocument.Parse(json); } catch { return $"{name} is not valid."; }
            }
            return null;
        }
    }

    /// Staff inbox of project leads (content key `project_inquiries`): list, change status / note, delete.
    [Route("api/project-inquiries")]
    public class ProjectInquiryAdminController : CmsCrudController<ProjectInquiry>
    {
        public ProjectInquiryAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "project_inquiries";
        protected override Task<string?> BeforeSaveAsync(ProjectInquiry e, bool isNew) =>
            Task.FromResult<string?>(ProjectInquiry.Statuses.Contains(e.InquiryStatus) ? null : "Status must be New, Contacted or Closed.");
    }

    /// Staff inbox of home-loan and interior requests from the Services pages (content key `service_requests`).
    [Route("api/service-requests")]
    public class ServiceRequestAdminController : CmsCrudController<ServiceRequest>
    {
        public ServiceRequestAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "service_requests";
        protected override Task<string?> BeforeSaveAsync(ServiceRequest e, bool isNew) =>
            Task.FromResult<string?>(ServiceRequest.Statuses.Contains(e.LeadStatus) ? null : "Status must be New, Contacted, InProgress, Done or Closed.");
    }
}
