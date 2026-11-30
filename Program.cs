
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Display-only properties (CourseCode, Images, ...) are not posted by forms
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// =====================================
// DATABASE CONNECTION
// =====================================

var connectionString =
    builder.Configuration.GetConnectionString("Portfolio");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'Portfolio' is missing. Configure it with User Secrets.");
}

builder.Services.AddSingleton(
    NpgsqlDataSource.Create(connectionString));

// =====================================
// REPOSITORIES
// =====================================

builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<AuthRepository>();

// Read-only queries for the public viewer pages
builder.Services.AddScoped<ViewerRepository>();

// Saves uploaded project photos to wwwroot/uploads
builder.Services.AddSingleton<ImageStorage>();
builder.Services.AddSingleton<DocumentStorage>();

// =====================================
// PASSWORD HASHER
// =====================================

builder.Services.AddScoped<PasswordHasher<AppUser>>();

// =====================================
// COOKIE AUTHENTICATION
// =====================================

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";

        options.LogoutPath = "/Auth/Logout";

        options.AccessDeniedPath = "/Auth/Login";

        options.Cookie.Name = "Portfolio.Auth";

        options.Cookie.HttpOnly = true;

        options.Cookie.SecurePolicy =
      CookieSecurePolicy.SameAsRequest;

        options.Cookie.SameSite =
            SameSiteMode.Lax;

        options.ExpireTimeSpan =
            TimeSpan.FromDays(1);

        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// =====================================
// MIDDLEWARE
// =====================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

// =====================================
// DEFAULT ROUTE
// THE PUBLIC VIEWER PAGE IS THE FIRST PAGE
// (anyone can look around; the pages that
// change data still ask for a login)
// =====================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Viewer}/{action=Index}/{id?}");

app.Run();
