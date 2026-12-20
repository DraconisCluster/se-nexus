using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MudBlazor.Services;
using NGController.Web.Components;
using NGController.Web.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMudServices();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Controller config files (main + discord). Singleton so the stores flush once on shutdown.
builder.Services.AddSingleton<NGController.Web.Services.ControllerConfigService>();
builder.Services.AddSingleton<NGController.Web.Services.IControllerConfigService>(sp =>
    sp.GetRequiredService<NGController.Web.Services.ControllerConfigService>());

// Discord bot: connects and shows Online while the web host runs
builder.Services.AddSingleton<NGController.Web.Services.DiscordService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<NGController.Web.Services.DiscordService>());

// Admin login (single account, hash stored in config)
builder.Services.Configure<AdminAuthOptions>(builder.Configuration.GetSection(AdminAuthOptions.SectionName));
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<AdminCredentialStore>();
builder.Services.AddSingleton<AdminLoginService>();

builder.Services.AddAuthentication(AdminAuthOptions.CookieScheme)
    .AddCookie(AdminAuthOptions.CookieScheme, options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.UseStaticFiles();

app.MapPost("/account/login", async (HttpContext http, AdminLoginService login) =>
{
    var form = await http.Request.ReadFormAsync();
    var password = form["password"].ToString();
    var returnUrl = form["returnUrl"].ToString();

    if (!login.IsConfigured)
        return Results.Redirect("/setup");

    if (!login.ValidatePassword(password))
        return Results.Redirect("/login?failed=1");

    var claims = new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "admin") };
    var identity = new System.Security.Claims.ClaimsIdentity(claims, AdminAuthOptions.CookieScheme);
    await http.SignInAsync(AdminAuthOptions.CookieScheme, new System.Security.Claims.ClaimsPrincipal(identity));

    // Only allow local redirects
    var target = Uri.IsWellFormedUriString(returnUrl, UriKind.Relative) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") ? returnUrl : "/";
    return Results.Redirect(target);
});

app.MapPost("/account/setup", async (HttpContext http, AdminCredentialStore store) =>
{
    // First-time setup only; once a password exists this endpoint does nothing
    if (store.IsConfigured)
        return Results.Redirect("/login");

    var form = await http.Request.ReadFormAsync();
    var password = form["password"].ToString();
    var confirm = form["confirm"].ToString();

    if (password.Length < 8)
        return Results.Redirect("/setup?error=length");

    if (password != confirm)
        return Results.Redirect("/setup?error=mismatch");

    store.SetPassword(password);
    return Results.Redirect("/login");
});

app.MapPost("/account/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(AdminAuthOptions.CookieScheme);
    return Results.Redirect("/login");
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// Load configs before anything else depends on them
_ = app.Services.GetRequiredService<NGController.Web.Services.IControllerConfigService>();

app.Run();
