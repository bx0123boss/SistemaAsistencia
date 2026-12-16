using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SistemaAsistencia.Web.Api;
using SistemaAsistencia.Web.Components;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.Hubs;
using SistemaAsistencia.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login?denegado=1";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSignalR();

builder.Services.AddScoped<Conexion>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<EmpleadoService>();
builder.Services.AddScoped<HorarioService>();
builder.Services.AddScoped<AsistenciaService>();
builder.Services.AddScoped<IncidenciaService>();
builder.Services.AddScoped<VacacionesService>();
builder.Services.AddScoped<HorasExtrasService>();
builder.Services.AddScoped<NominaService>();
builder.Services.AddScoped<ReporteService>();
builder.Services.AddScoped<ConfiguracionService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<CredencialQrService>();
builder.Services.AddScoped<ChecadorService>();
builder.Services.AddScoped<QrCodeImageService>();
builder.Services.AddScoped<DispositivoEmpleadoService>();
builder.Services.AddScoped<QrDinamicoService>();
builder.Services.AddScoped<ChecadorMovilService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Se permite HTTP directo en la red local. HTTPS sigue disponible para las vistas móviles.
// app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/auth/login", async (
    HttpContext httpContext,
    AuthService authService,
    [FromForm] string nombreUsuario,
    [FromForm] string password,
    [FromForm] string? returnUrl) =>
{
    var sesion = await authService.AutenticarAsync(nombreUsuario, password);
    if (sesion is null)
        return Results.Redirect("/login?error=1");

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, sesion.Id.ToString()),
        new(ClaimTypes.Name, sesion.NombreUsuario),
        new("NombreCompleto", sesion.NombreCompleto)
    };

    foreach (string rol in sesion.Roles)
        claims.Add(new Claim(ClaimTypes.Role, rol));

    foreach (string permiso in sesion.Permisos)
        claims.Add(new Claim("Permiso", permiso));

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

    string destino = !string.IsNullOrWhiteSpace(returnUrl) && Uri.IsWellFormedUriString(returnUrl, UriKind.Relative)
        ? returnUrl
        : "/";

    return Results.Redirect(destino);
});

app.MapPost("/auth/setup", async (
    AuthService authService,
    [FromForm] string nombreUsuario,
    [FromForm] string nombreCompleto,
    [FromForm] string password) =>
{
    try
    {
        await authService.CrearPrimerAdministradorAsync(nombreUsuario, nombreCompleto, password);
        return Results.Redirect("/login?creado=1");
    }
    catch
    {
        return Results.Redirect("/login?errorSetup=1");
    }
});

app.MapPost("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapChecadorEndpoints();
app.MapHub<ChecadorHub>("/hubs/checador");

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
