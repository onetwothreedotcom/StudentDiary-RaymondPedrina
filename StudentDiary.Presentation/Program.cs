using Microsoft.EntityFrameworkCore;
using StudentDiary.Infrastructure.Data;
using StudentDiary.Services.Interfaces;
using StudentDiary.Services.Services;
using StudentDiary.Presentation.Configuration;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Configure application settings
var studentDiaryOptions = builder.Configuration.GetSection(StudentDiaryOptions.SectionName).Get<StudentDiaryOptions>() ?? new StudentDiaryOptions();
builder.Services.Configure<StudentDiaryOptions>(builder.Configuration.GetSection(StudentDiaryOptions.SectionName));

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

if (builder.Environment.IsProduction())
{
    builder.Logging.AddEventLog();
}

// Add services to the container
builder.Services.AddControllersWithViews(options =>
{
    // Add model binding validation
    options.ModelValidatorProviders.Clear();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// Configure Entity Framework with connection resilience
builder.Services.AddDbContext<StudentDiaryContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    
    options.UseSqlite(connectionString, sqliteOptions =>
    {
        sqliteOptions.CommandTimeout(30);
    });
    
    // Enable sensitive data logging in development
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
    
    // Enable query logging
    options.LogTo(Console.WriteLine, LogLevel.Information);
});

// Register application services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDiaryService, DiaryService>();

// Configure session with enhanced security
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.Name = "StudentDiary.Session";
});

// Configure distributed memory cache for session storage
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();

// Configure security headers
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// Configure HSTS
builder.Services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(365);
});

// Configure compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// Configure antiforgery tokens
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.HeaderName = "X-CSRF-TOKEN";
});


var app = builder.Build();

// Ensure database is created and up to date
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<StudentDiaryContext>();
    try
    {
        context.Database.EnsureCreated();
        
        // In production, you might want to use migrations instead:
        // context.Database.Migrate();
        
        app.Logger.LogInformation("Database initialized successfully");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred while initializing the database");
    }
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseForwardedHeaders();
}

// Security middleware
app.UseHttpsRedirection();

// Add security headers
app.Use(async (context, next) =>
{
    // Security headers
    context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Add("X-Frame-Options", "DENY");
    context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
    
    // Content Security Policy
    var csp = "default-src 'self'; " +
              "script-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com; " +
              "style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com; " +
              "font-src 'self' https://cdnjs.cloudflare.com; " +
              "img-src 'self' data: https:; " +
              "connect-src 'self'";
    context.Response.Headers.Add("Content-Security-Policy", csp);
    
    await next();
});

// Enable response compression
app.UseResponseCompression();

// Static files with caching
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        const int durationInSeconds = 60 * 60 * 24 * 30; // 30 days
        ctx.Context.Response.Headers["Cache-Control"] = $"public,max-age={durationInSeconds}";
    }
});

// Routing
app.UseRouting();

// Session management
app.UseSession();

// Authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

// Request logging middleware
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Request: {Method} {Path} from {RemoteIp}", 
        context.Request.Method, 
        context.Request.Path, 
        context.Connection.RemoteIpAddress);
    
    await next();
});

// Configure routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Add additional routes
app.MapControllerRoute(
    name: "diary",
    pattern: "diary/{action=Index}/{id?}",
    defaults: new { controller = "Diary" });

app.MapControllerRoute(
    name: "auth",
    pattern: "account/{action=Login}",
    defaults: new { controller = "Auth" });

// Health check endpoint
app.MapGet("/health", async context =>
{
    await context.Response.WriteAsync("Healthy");
});

// Application information endpoint (development only)
if (app.Environment.IsDevelopment())
{
    app.MapGet("/info", async context =>
    {
        var info = new
        {
            Environment = app.Environment.EnvironmentName,
            Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(),
            MachineName = Environment.MachineName,
            ProcessId = Environment.ProcessId,
            WorkingSet = Environment.WorkingSet,
            Timestamp = DateTime.UtcNow
        };
        
        await context.Response.WriteAsJsonAsync(info);
    });
}

// Graceful shutdown
app.Lifetime.ApplicationStopping.Register(() =>
{
    app.Logger.LogInformation("Student Diary application is shutting down...");
});

app.Logger.LogInformation("Student Diary application started successfully");

app.Run();
