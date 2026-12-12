using BroxDistribution;
using BroxDistribution.Models;
using BroxDistribution.Repositories;
using BroxDistribution1.Models;
using BroxDistribution1.Repositories;
using BroxDistribution1.Services;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Behind Caddy/Docker the app sees plain http; trust X-Forwarded-Proto so canonicals and redirects are https.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// SEO configuration
builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection(SiteOptions.SectionName));
builder.Services.Configure<BusinessOptions>(builder.Configuration.GetSection(BusinessOptions.SectionName));
builder.Services.Configure<AnalyticsOptions>(builder.Configuration.GetSection(AnalyticsOptions.SectionName));
builder.Services.AddSingleton<ISiteUrls, SiteUrls>();
builder.Services.AddSingleton<PageSeo>();

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "image/svg+xml", "application/xml" });
});
builder.Services.AddOutputCache();

// Add Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Logout";
        options.AccessDeniedPath = "/Admin/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = true;
    });

// Add Email Service
builder.Services.AddHttpClient<IEmailService, EmailService>();

// Register JSON File Repositories as Singletons
builder.Services.AddSingleton<AdminRepository>();
builder.Services.AddSingleton<WineRepository>();
builder.Services.AddSingleton<ContactRepository>();
builder.Services.AddSingleton<BlockedClientRepository>();
builder.Services.AddSingleton<SubmissionLogRepository>();
builder.Services.AddSingleton<ProducerRepository>();
builder.Services.AddSingleton<PageContentRepository>();
builder.Services.AddSingleton<GuideRepository>();
builder.Services.AddSingleton<WineCatalogue>();
builder.Services.AddSingleton<WineImageStore>();
builder.Services.AddSingleton<ContactEmailBuilder>();
builder.Services.AddSingleton<ContentPages>();

// Contact form spam protection
builder.Services.AddSingleton<SpamGuard>();

// Configure SMTP Settings
builder.Services.Configure<GraphMailSettings>(builder.Configuration.GetSection("GraphMail"));

// Cloudflare Turnstile - inert until SiteKey and SecretKey are supplied
builder.Services.Configure<TurnstileSettings>(builder.Configuration.GetSection("Turnstile"));
builder.Services.AddHttpClient<TurnstileVerifier>();

var app = builder.Build();

// ⭐ FIX: Create a scope to resolve singleton services
await SeedInitialData(app.Services);
// Gives every wine a slug, UpdatedAt and image size (writes to wines.json once).
await app.Services.GetRequiredService<WineCatalogue>().BackfillAsync();

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        // asp-append-version adds ?v=hash, so those files can be cached forever.
        var isVersioned = context.Context.Request.Query.ContainsKey("v");
        context.Context.Response.Headers[HeaderNames.CacheControl] = isVersioned
            ? "public, max-age=31536000, immutable"
            : "public, max-age=604800";
    },
});

app.UseRouting();
app.UseOutputCache();

// ⭐ FIX: Add UseAuthentication BEFORE UseAuthorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");



app.Run();

async Task SeedInitialData(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var scopedServices = scope.ServiceProvider;

    try
    {
        Console.WriteLine("🔄 Starting seed process...");
        
        // Get IWebHostEnvironment to check paths
        var env = scopedServices.GetRequiredService<IWebHostEnvironment>();
        var dataPath = AppDataPaths.Root(env);
        Console.WriteLine($"📂 Data folder path: {dataPath}");
        Console.WriteLine($"📂 Content root: {env.ContentRootPath}");

        // Ensure directory exists
        if (!Directory.Exists(dataPath))
        {
            Directory.CreateDirectory(dataPath);
            Console.WriteLine("✅ App_Data folder created");
        }
        else
        {
            Console.WriteLine("ℹ️ App_Data folder already exists");
        }

        // Seed Admin
        Console.WriteLine("👤 Getting AdminRepository...");
        var adminRepo = scopedServices.GetRequiredService<AdminRepository>();
        
        Console.WriteLine("👤 Calling GetAllAsync for admins...");
        var admins = await adminRepo.GetAllAsync();
        Console.WriteLine($"👤 Found {admins.Count()} existing admins");
        
        if (!admins.Any())
        {
            Console.WriteLine("👤 Adding admin user...");
            await adminRepo.AddAsync(new Admin
            {
                Username = "admin",
                Email = "admin@broxdistribution.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("sZI6pk</t:742qDw"),
                CreatedAt = DateTime.Now
            });
            Console.WriteLine("✅ Admin user created! Username: admin");
        }
        else
        {
            Console.WriteLine("ℹ️ Admin already exists, skipping...");
        }
        
        var wineRepo = scopedServices.GetRequiredService<WineRepository>();
        
        Console.WriteLine("🍷 Calling GetAllAsync for wines...");
        var wines = await wineRepo.GetAllAsync();
        Console.WriteLine($"🍷 Found {wines.Count()} existing wines");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Seed error: {ex.Message}");
        Console.WriteLine($"❌ Inner exception: {ex.InnerException?.Message}");
        Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");
        throw;
    }
}

/// <summary>Exposed for WebApplicationFactory in the test project.</summary>
public partial class Program;
