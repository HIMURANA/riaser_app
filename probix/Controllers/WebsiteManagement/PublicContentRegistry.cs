using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.ObjectModel;

namespace ProBix.Controllers.WebsiteManagement;

/// Canonical page/section vocabulary shared by the public-site contract and generic CMS editors.
/// This is intentionally read-only: adding a new public section requires registering its renderer and owner first.
/// Cache contract: every public read endpoint sends "Cache-Control: public, max-age=60", so an admin save appears on the
/// website within about 60 seconds (the Next.js side revalidates on the same window). There is no push invalidation;
/// a save is not instant, and a reload within that minute may still show the previous text.
public static class PublicContentRegistry
{
    /// Kind of an entry that only groups repeatable blocks (no heading row of its own).
    public const string BlocksKind = "blocks";
    /// Kind of an entry whose heading / visibility / order the public page really reads from a SiteSection row.
    /// Entries of any other kind are documentation of who owns that part of the page; they are not editable here,
    /// because the renderer would silently ignore a row saved against them.
    public const string SectionKind = "section";

    public sealed record SectionDefinition(string Key, string Owner, string Kind, bool SupportsBlocks = false);
    public sealed record PageDefinition(string Key, string Label, string Owner, IReadOnlyList<SectionDefinition> Sections);

    private static readonly IReadOnlyList<PageDefinition> Pages = new ReadOnlyCollection<PageDefinition>(new[]
    {
        // Home: all nine bands read their heading, visibility and order from a SiteSection row (the items of
        // testimonials / partners / faq come from their own tables), and the "help" band groups four block lists.
        Page("home", "Home", "Website",
            ("ai", "Website", SectionKind, true), ("areas", "Website", SectionKind, false), ("exclusive", "Website", SectionKind, false),
            ("help", "Website", SectionKind, false), ("stats", "Website", SectionKind, true), ("testimonials", "Website", SectionKind, false),
            ("partners", "Website", SectionKind, false), ("faq", "Website", SectionKind, false), ("explore", "Website", SectionKind, true),
            ("help_audience", "Website", BlocksKind, true), ("help_pillars", "Website", BlocksKind, true), ("help_steps", "Website", BlocksKind, true), ("help_payment", "Website", BlocksKind, true)),
        Page("add-property", "Add property", "Submission", ("how", "Website", SectionKind, true), ("trust", "Website", BlocksKind, true), ("guide", "Website", BlocksKind, true)),
        // From here down, entries of a kind other than "section" / "blocks" only record who owns that part of the page.
        // They have their own admin screen (or are deliberately static), so they are not selectable in Page Sections.
        Page("properties", "Properties", "Product", ("results", "Product", "static", false)),
        Page("projects", "Projects", "Website", ("results", "Website", "dedicated", false)),
        Page("area-guides", "Area guides", "Website", ("results", "Website", "dedicated", false)),
        Page("property-guide", "Property guide", "Website", ("results", "Website", "dedicated", false)),
        Page("loan-calculator", "Loan calculator", "Website", ("calculator", "Website", BlocksKind, true)),
        Page("land-calculator", "Land calculator", "Website", ("calculator", "Website", BlocksKind, true)),
        Page("home-loan", "Home loan", "Website", ("loan_why", "Website", BlocksKind, true), ("flow", "Website", SectionKind, false), ("talk", "Website", SectionKind, false)),
        Page("interior", "Interior", "Website", ("interior_why", "Website", BlocksKind, true), ("interior_process", "Website", BlocksKind, true), ("interior_form", "Website", BlocksKind, true)),
        Page("blog", "Blog", "Website", ("results", "Website", "dedicated", false)),
        Page("about", "About us", "Website", ("story", "Company", "dedicated", false)),
        Page("career", "Career", "Company/Recruitment", ("core_values", "Website", BlocksKind, true), ("jobs", "Recruitment", "dedicated", false)),
        Page("contact", "Contact us", "Company", ("hours", "Company", "settings", false), ("form", "Website", SectionKind, false), ("map", "Website", SectionKind, false)),
        Page("privacy", "Privacy policy", "Company", ("policy", "Company", "dedicated", false)),
        Page("site-closing", "Shared closing", "Website", ("advisor_cta", "Website", SectionKind, false)),
    });

    public static IReadOnlyList<PageDefinition> All => Pages;

    public static bool IsPage(string? page) => Pages.Any(x => string.Equals(x.Key, page?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsSection(string? page, string? section)
    {
        var definition = Pages.FirstOrDefault(x => string.Equals(x.Key, page?.Trim(), StringComparison.OrdinalIgnoreCase));
        return definition != null && definition.Sections.Any(x => x.Kind == SectionKind && string.Equals(x.Key, section?.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsBlockSection(string? page, string? section) =>
        Pages.FirstOrDefault(x => string.Equals(x.Key, page?.Trim(), StringComparison.OrdinalIgnoreCase))?.Sections
            .Any(x => string.Equals(x.Key, section?.Trim(), StringComparison.OrdinalIgnoreCase) && x.SupportsBlocks) == true;

    private static PageDefinition Page(string key, string label, string owner, params (string Key, string Owner, string Kind, bool SupportsBlocks)[] sections) =>
        new(key, label, owner, sections.Select(x => new SectionDefinition(x.Key, x.Owner, x.Kind, x.SupportsBlocks)).ToArray());
}

[ApiController]
[AllowAnonymous]
[Route("api/public/site/registry")]
public sealed class PublicContentRegistryController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(new { success = true, data = PublicContentRegistry.All });
    }
}
