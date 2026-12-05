using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ProBix.Data;
using ProBix.Data.Seeders;
using ProBix.Hubs;
using ProBix.Middleware;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Recruitment;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// PostgreSQL (Npgsql). Connection string comes from ConnectionStrings:DefaultConnection, or the
// environment variable ConnectionStrings__DefaultConnection, which overrides the file.
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(defaultConnection))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

builder.Services.AddDbContext<AppDbContext>(option => option.UseNpgsql(
    defaultConnection,
    npgsql => npgsql.CommandTimeout(90)));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ILeadRepository, LeadRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IMediaRequestRepository, MediaRequestRepository>();
builder.Services.AddScoped<IAdCampaignRepository, AdCampaignRepository>();
builder.Services.AddSingleton<MasterDataCacheService>();
builder.Services.AddScoped<MenuPermissionSeeder>();
builder.Services.AddScoped<DemoSeeder>();
builder.Services.AddScoped<DemoRecruitmentSeeder>();
builder.Services.AddSingleton<DemoMaskingService>();

// ZkTeco: real-time punch-in stream (runs the entire lifetime of the app)
builder.Services.AddHostedService<ZkTecoStreamService>();

// ZkTeco: daily 11:59 PM sync to finalise clock-out times
builder.Services.AddHostedService<MidnightSyncService>();


builder.Services.AddScoped<IWhatsAppService, WhatsAppService>();
builder.Services.AddScoped<IWhatsAppNotificationService, WhatsAppNotificationService>();
builder.Services.AddScoped<ISignedLinkService, SignedLinkService>();
builder.Services.AddScoped<IMenuPermissionChecker, MenuPermissionChecker>();
builder.Services.AddScoped<ProBix.Service.Media.IMediaActorResolver, ProBix.Service.Media.MediaActorResolver>();
builder.Services.AddScoped<ProBix.Service.Media.IMediaPublishService, ProBix.Service.Media.MediaPublishService>();
builder.Services.AddScoped<ProBix.Service.Media.IMediaWorkflowService, ProBix.Service.Media.MediaWorkflowService>();
builder.Services.Configure<ProBix.Service.Media.Meta.MetaMarketingOptions>(builder.Configuration.GetSection("MetaMarketing"));
builder.Services.AddHttpClient<ProBix.Service.Media.Meta.MetaGraphClient>();
builder.Services.AddScoped<ProBix.Service.Media.IAdCampaignService, ProBix.Service.Media.AdCampaignService>();
builder.Services.AddHostedService<ProBix.Service.Media.AdInsightsSyncService>();
builder.Services.AddScoped<ProBix.Service.Media.Meta.IMetaLeadIngestService, ProBix.Service.Media.Meta.MetaLeadIngestService>();
builder.Services.AddSingleton<ProBix.Service.Media.Meta.MetaLeadQueue>();
builder.Services.AddHostedService<ProBix.Service.Media.Meta.MetaLeadWebhookWorker>();
builder.Services.AddHostedService<ProBix.Service.Media.Meta.MetaLeadReconciliationService>();
builder.Services.AddSingleton<ICvStorageService, CvStorageService>();
builder.Services.AddSingleton<ICvParserService, CvParserService>();
builder.Services.AddScoped<ICandidateIntakeService, CandidateIntakeService>();
builder.Services.AddSingleton<IEmailSender, EmailSender>();
builder.Services.AddScoped<IWhatsAppTemplateService, WhatsAppTemplateService>();
builder.Services.AddScoped<LetterDocumentService>();
builder.Services.AddScoped<ILeaveBalanceService, LeaveBalanceService>();
builder.Services.AddScoped<IEmailApplicationService, EmailApplicationService>();
builder.Services.AddSingleton<ImapIntakeService>();
builder.Services.AddSingleton<IImapIntakeRunner>(sp => sp.GetRequiredService<ImapIntakeService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<ImapIntakeService>());
builder.Services.AddScoped<PayslipDocumentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
// Public property submissions (Add Property flow), AI assist and private photo storage.
builder.Services.AddSingleton<ProBix.Service.Submission.ISubmissionImageStorage, ProBix.Service.Submission.SubmissionImageStorage>();
builder.Services.AddScoped<ProBix.Service.Submission.ISubmissionService, ProBix.Service.Submission.SubmissionService>();
builder.Services.AddScoped<ProBix.Service.Submission.IPropertyTextParser, ProBix.Service.Submission.PropertyTextParser>();
builder.Services.AddScoped<AttendanceReportOrchestrator>();
builder.Services.AddScoped<MonthlyAttendanceSummaryService>();
builder.Services.AddScoped<ProBix.Service.Reports.IManagementReportService, ProBix.Service.Reports.ManagementReportService>();
builder.Services.AddScoped<ProBix.Service.Reports.ManagementReportSender>();
builder.Services.AddScoped<IProductPhoneCheckService, ProductPhoneCheckService>();
builder.Services.AddHostedService<ProBix.Service.Reports.ManagementReportDeliveryService>();
builder.Services.AddScoped<PayrollCalculationService>();
builder.Services.AddScoped<CommissionRuleResolver>();
builder.Services.AddScoped<CommissionTierService>();
builder.Services.AddScoped<SaleConfirmationService>();
builder.Services.AddHostedService<DailyAttendanceReportService>();
builder.Services.AddHostedService<FollowUpReminderService>();
builder.Services.AddScoped<ILeadFollowUpSlaService, LeadFollowUpSlaService>();
builder.Services.AddScoped<IAdQueryService, AdQueryService>();
builder.Services.AddSingleton<ILeadVoiceNoteStorage, LeadVoiceNoteStorage>();
builder.Services.AddHostedService<AdQueryOverdueService>();
builder.Services.AddHostedService<ProBix.Service.Submission.SubmissionOverdueService>();
builder.Services.AddHostedService<LeadFollowUpSlaBackgroundService>();
builder.Services.AddHostedService<HrDailyWhatsAppDigestService>();

builder.Services.AddSignalR();
builder.Services.AddScoped<ProBix.Service.Messaging.WhatsAppInboxService>();
builder.Services.AddScoped<ProBix.Service.Messaging.AiChatService>();

//builder.Services.AddControllers()
//    .AddNewtonsoftJson();

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
// Public property search: in-memory snapshot of published listings (see Service/Listing/PublicListingStore.cs)
builder.Services.AddSingleton<ProBix.Service.Listing.IPublicListingStore, ProBix.Service.Listing.PublicListingStore>();
builder.Services.AddHostedService<ProBix.Service.Listing.PublicListingRefreshService>();
builder.Services.AddResponseCompression(o => { o.EnableForHttps = true; });
builder.Services.AddHttpClient();

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

// Access configuration directly from IConfiguration
var configuration = builder.Configuration;

// Initialize services
KeyManagementService keyManagementService = new KeyManagementService();

builder.Services.AddSingleton(keyManagementService);

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ProBix API", Version = "v1" });

    // Configure Swagger to use JWT Bearer authentication
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer' [space] and then your token in the text input below."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Configure JWT authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(0),
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
        ValidAudience = builder.Configuration["JwtSettings:Audience"],
        IssuerSigningKey = new RsaSecurityKey(keyManagementService.Rsa)
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // allow token in querystring for SignalR (both hubs)
            var accessToken = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(accessToken) &&
                (context.HttpContext.Request.Path.StartsWithSegments("/chathub") ||
                 context.HttpContext.Request.Path.StartsWithSegments("/api/timeclockhub") ||
                 context.HttpContext.Request.Path.StartsWithSegments("/api/whatsappinboxhub")))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// Default-deny: every endpoint needs a logged-in user unless it is marked [AllowAnonymous] (public website API,
// webhooks, ZKTeco devices, sign-in / OTP). What a logged-in user may do is decided by menu permissions
// (IMenuPermissionChecker / [RequirePermission]), never by role ids or departments.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddAutoMapper(config =>
{
    config.AddProfile<MappingProfile>(); // Register your profile here
});

// allow your Angular app origin (change to production origin)
// Extra origins (e.g. the new Next.js public website) come from configuration: Cors:ExtraOrigins = ["https://...", ...]
var extraCorsOrigins = builder.Configuration.GetSection("Cors:ExtraOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options => options.AddPolicy("AngularApp", p =>
    p.WithOrigins(
        "http://172.27.0.34",
        "http://localhost:4200",
        "http://propertyindexbd.com",
        "http://www.propertyindexbd.com",
        "https://propertyindexbd.com",
        "https://www.propertyindexbd.com"
    ).WithOrigins(extraCorsOrigins)
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

// Public careers-form applications: a few per minute per client, so the anonymous endpoint can't be flooded.
builder.Services.AddRateLimiter(options =>
{
    // The website's Next.js server fetches the first page of listings for every visitor from ONE IP. It proves itself with a shared secret
    // header (Public:InternalKey / env Public__InternalKey) and is not throttled; browsers calling the API directly stay limited per visitor.
    var internalKey = builder.Configuration["Public:InternalKey"];
    bool IsInternal(HttpContext c) =>
        !string.IsNullOrEmpty(internalKey) && c.Request.Headers.TryGetValue("X-Internal-Key", out var sent) &&
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(sent.ToString()), System.Text.Encoding.UTF8.GetBytes(internalKey));


    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Public Add Property: a seller submits once in a while. 5 per 10 minutes per client.
    options.AddPolicy("public-submit", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
    // AI assist costs money: 6 per minute per client (a per-day budget is enforced in the controller).
    options.AddPolicy("public-ai", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 6, Window = TimeSpan.FromMinutes(1) }));
    // Property ID lookup: enough for real use, too slow to enumerate IDs.
    options.AddPolicy("public-lookup", httpContext =>
        IsInternal(httpContext)
            ? System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter("internal")
            : System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
    // Sign-in, sign-up, OTP and password reset: 10 attempts per minute per client. Enough for a person who mistypes,
    // too slow to guess a password or a one-time code.
    options.AddPolicy("auth-attempts", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // Public listing/read endpoints.
    options.AddPolicy("public-read", httpContext =>
        IsInternal(httpContext)
            ? System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter("internal")
            : System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1) }));
    // Website live chat: a visitor opens a chat rarely (5 per 10 minutes); sending and polling for replies (every few seconds) need more room.
    options.AddPolicy("public-chat-start", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
    // AI assistant messages cost money (one model call each): 12 a minute per client.
    options.AddPolicy("public-ai-chat", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("public-chat", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 90, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("public-apply", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

// Local testing against the live database: set Local__SkipBackgroundJobs=true so this copy only serves requests
// and does not also run the WhatsApp / reminder / SLA / device-polling jobs the real server already runs.
if (builder.Configuration.GetValue<bool>("Local:SkipBackgroundJobs"))
{
    foreach (var hosted in builder.Services.Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)).ToList())
        builder.Services.Remove(hosted);
}

// Local runs against the live DB: set Local__DisableBackgroundJobs=true so this copy does not also send reminders / reports, poll devices or mailboxes.
if (builder.Configuration.GetValue<bool>("Local:DisableBackgroundJobs"))
{
    foreach (var hosted in builder.Services.Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)).ToList())
        builder.Services.Remove(hosted);
}

var app = builder.Build();

// Every endpoint must declare its permission (see Service/Access/EndpointPermissionValidator).
// `dotnet run -- --list-unguarded` prints the offenders and exits without touching the database.
if (args.Contains("--list-unguarded"))
{
    var unguarded = EndpointPermissionValidator.FindUnguarded(app.Services);
    Console.WriteLine($"UNGUARDED {unguarded.Count}");
    foreach (var line in unguarded) Console.WriteLine(line);
    return;
}
EndpointPermissionValidator.Validate(app);
app.UseResponseCompression();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var seeder = new DbSeeder(db);
    await seeder.SeedAsync();

    var menuPermissionSeeder = scope.ServiceProvider.GetRequiredService<MenuPermissionSeeder>();
    await menuPermissionSeeder.SeedAsync(); // Auto-generate new permissions

    // Permission-only access keys (Access Rules group) + one-time backfill of the old hard-coded rules (see AccessKeySeeder)
    if (await new AccessKeySeeder(db, app.Logger).SeedAsync())
        scope.ServiceProvider.GetRequiredService<IMenuPermissionChecker>().Invalidate();

    // Default website content (home sections, help blocks, area highlights): adds only what is missing, never overwrites edits
    await new SiteContentSeeder(db).SeedAsync();
    await new SiteDefaultsSeeder(db).SeedAsync(); // site settings, header / footer menus, per-page SEO + banner texts
    await new HeroSettingsSeeder(db).SeedAsync(); // backfill banner copy from Page Texts without replacing media or edits
    await new WebsitePermissionSeeder(db).GrantSeoExpertAsync(); // full Website Management access for SEO Expert
    await new GuideContentSeeder(db).SeedAsync(); // area guides, property guide, loan banks (from Data/Seeders/SeedFiles)
    await new CompanyContentSeeder(db, app.Configuration).SeedAsync(); // about / career / contact from the old site
    await new BlogContentSeeder(db).SeedAsync(); // old blog posts + categories (Data/Seeders/SeedFiles)
    await new ServiceContentSeeder(db).SeedAsync(); // interior services, interior / home-loan blocks and FAQs

    // Dedicated read-only demo role/user (no-op unless Demo:SourceRoleId is configured)
    await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync();

    // Sample circulars/candidates/interviews for the demo (no-op unless Demo:SeedRecruitment is true)
    await scope.ServiceProvider.GetRequiredService<DemoRecruitmentSeeder>().SeedAsync();

    // WhatsApp chats with no Form Query yet (old chats, or a missed one) get their query, without notifications. Idempotent.
    try
    {
        var imported = await scope.ServiceProvider.GetRequiredService<IAdQueryService>().ImportWhatsAppChatsAsync();
        if (imported > 0) app.Logger.LogInformation("Imported {Count} WhatsApp chats into Form Queries.", imported);
    }
    catch (Exception ex) { app.Logger.LogError(ex, "Importing WhatsApp chats into Form Queries failed."); }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
var reportsPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads", "reports");
Directory.CreateDirectory(reportsPath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads",
    // --- ADD THIS SECTION ---
    OnPrepareResponse = ctx =>
    {
        // Replace with your exact frontend URL
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "https://propertyindexbd.com");
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Credentials", "true");
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Methods", "GET, OPTIONS");
    }
    // ------------------------
});

app.UseHttpsRedirection();

app.UseCors("AngularApp");
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Read-only + masking for demo sessions (must run after authentication)
app.UseMiddleware<DemoGuardMiddleware>();

app.MapControllers();

// REQUIRED FOR SIGNALR
app.MapHub<ChatHub>("/chathub");
app.MapHub<TimeClockHub>("/api/timeclockhub");
app.MapHub<WhatsAppInboxHub>("/api/whatsappinboxhub");

app.Run();
