using Laqeetha.Web.Business.Factories;
using Laqeetha.Web.Business.Services;
using Laqeetha.Web.Business.Services.Interfaces;
using Laqeetha.Web.Controllers;
using Laqeetha.Web.Controllers.Api;
using Laqeetha.Web.DataAccess.Context;
using Laqeetha.Web.DataAccess.Repositories;
using Laqeetha.Web.DataAccess.Repositories.Interfaces;
using Laqeetha.Web.DataAccess.Seed;
using Laqeetha.Web.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// MVC: controllers with Razor views (pages) and API controllers under /api.
builder.Services.AddControllersWithViews(options =>
{
    // Every POST, PUT and DELETE must carry a valid anti-forgery token (GET requests never change state).
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // For /api: a failed anti-forgery check returns 400 INVALID_ANTIFORGERY_TOKEN as JSON.
    options.Filters.Add(new AntiforgeryErrorFilter());

    // For /api: exceptions become the JSON error body (409 business rules, 500 unexpected errors).
    options.Filters.Add<ApiExceptionFilter>();
});

// For /api: model validation failures and malformed JSON return 400 VALIDATION_FAILED with the field errors.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context => ApiErrorResponses.ValidationFailed(context.ModelState);
});

// Anti-forgery: pages read the token from the meta tag in _Layout and send it in this header.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

// Swagger: the API documentation, generated from the API controllers and their attributes (the page is mapped below).
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Laqeetha API", Version = "v1", Description = ApiDocs.Description });

    // Only the real API. Some page controllers also use attribute routes, for example /Claims/Review.
    options.DocInclusionPredicate((_, api) => api.RelativePath!.StartsWith("api/"));

    // The summaries start with the endpoint number, so this is the order EP-01, EP-02, ...
    options.OrderActionsBy(api => api.ActionDescriptor.EndpointMetadata.OfType<IEndpointSummaryMetadata>().Single().Summary);

    options.DescribeAllParametersInCamelCase();
    options.SupportNonNullableReferenceTypes();
    options.OperationFilter<JsonOnlyOperationFilter>();
});

// Clock: code that needs the current time asks for TimeProvider, so tests can replace it with a test clock.
// The authentication cookie also uses this clock for its 30-minute idle timeout.
builder.Services.AddSingleton(TimeProvider.System);

// Database: SQL Server through EF Core.
builder.Services.AddDbContext<LaqeethaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Keys that protect the login cookie and the anti-forgery token: stored in the database, so users stay logged in
// after a restart (the files of the server are lost). The fixed name lets every instance read the same cookies.
builder.Services.AddDataProtection()
    .SetApplicationName("Laqeetha")
    .PersistKeysToDbContext<LaqeethaDbContext>();

// GET /health asks the database for an answer (mapped below).
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

// Identity (users and roles stored by EF Core) with ONE cookie authentication scheme for pages and /api.
builder.Services.AddIdentity<User, AppRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        // Password policy (NFR-02): minimum 8 characters + PasswordPolicyValidator (a letter and a digit).
        PasswordPolicyValidator.ConfigureOptions(options.Password);
    })
    .AddEntityFrameworkStores<LaqeethaDbContext>()
    .AddPasswordValidator<PasswordPolicyValidator>()
    .AddClaimsPrincipalFactory<UserClaimsFactory>();   // the name and number for the user menu

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Laqeetha.Auth";
    options.Cookie.HttpOnly = true;                              // not readable from JavaScript
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;     // sent over HTTPS only
    options.Cookie.SameSite = SameSiteMode.Lax;

    // Idle timeout (NFR-03): the session ends after 30 minutes without a request.
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.Events.OnCheckSlidingExpiration = context =>
    {
        // Renew the 30-minute window on EVERY authenticated request (by default it renews only after half of it).
        context.ShouldRenew = true;
        return Task.CompletedTask;
    };

    // Pages: redirect to the login page / the access denied page.
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Home/AccessDenied";

    // /api: never redirect. Return 401 or 403 with the JSON error body.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return context.Response.WriteAsJsonAsync(ApiErrorResponses.Unauthenticated);
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return context.Response.WriteAsJsonAsync(ApiErrorResponses.Forbidden);
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Role-based access control (FR-05). Not logged in -> 401, wrong role -> 403 (see the cookie events above).
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.Authenticated, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Policies.StudentOnly, policy => policy.RequireRole(AppRole.Student));
    options.AddPolicy(Policies.OfficerOnly, policy => policy.RequireRole(AppRole.SecurityOfficer));
});

// For /api: a wrong role on POST/PUT/DELETE is reported after the anti-forgery check (API-D2 check order).
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationResultHandler>();

// Repositories and unit of work: one instance per HTTP request (same DbContext).
builder.Services.AddScoped<ILostReportRepository, LostReportRepository>();
builder.Services.AddScoped<IFoundItemRepository, FoundItemRepository>();
builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<IHandoverRepository, HandoverRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IAuthorizedOfficerRepository, AuthorizedOfficerRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Business services.
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ILostReportService, LostReportService>();
builder.Services.AddScoped<IFoundItemService, FoundItemService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IHandoverService, HandoverService>();

// Factories (Factory pattern): NotificationFactory builds the claim notifications.
builder.Services.AddScoped<INotificationFactory, NotificationFactory>();

// The logged-in caller, read from the cookie claims of the current request.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

var app = builder.Build();

// Create/update the database with the migrations: always in Development, and in other environments
// only when the setting Database:MigrateOnStartup is true (default false).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LaqeethaDbContext>();
    await db.Database.MigrateAsync();

    // Sample data: Development only, never in production.
    if (app.Environment.IsDevelopment())
    {
        await DevelopmentSeeder.SeedAsync(db);
    }
}

// Outside Development: friendly error page, HSTS and HTTPS redirection.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

// Swagger page: GET /swagger, open to everyone in every environment. It shows only what the public code already shows.
// "Try it out" uses the login cookie of the browser, and the script adds the anti-forgery token (it is never skipped).
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "Laqeetha API";
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Laqeetha API v1");
    options.InjectJavascript("/js/swagger-antiforgery.js");
    options.UseRequestInterceptor("(request) => { return addAntiforgeryToken(request); }");
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// GET /health, open to everyone: 200 when the database answers, 503 when it does not.
// It returns only the status and the deployed commit (the host sets RENDER_GIT_COMMIT).
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(new
    {
        status = report.Status.ToString(),
        commit = app.Configuration["RENDER_GIT_COMMIT"] ?? "unknown"
    })
});

// API controllers use attribute routes (/api/...).
app.MapControllers();

// Pages use the conventional route.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
