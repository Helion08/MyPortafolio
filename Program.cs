using Paket;
using MyPortafolio.Utilities.Services;
var builder = WebApplication.CreateBuilder(args);
//Services
builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
});

// Registrar servicio de autenticación
builder.Services.AddScoped<SecureAuthService>();
// O si usas la opción simple:
builder.Services.AddSingleton<SecureAuthService>();

var app = builder.Build();
//Midlewares
app.UseSession();
app.UseStaticFiles();
app.UseRouting();

// Añadido: configurar routing y autorización en el pipeline
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "File",
    pattern: "{controller=File}/{action=FileIndex}/{id?}");


app.Run();
