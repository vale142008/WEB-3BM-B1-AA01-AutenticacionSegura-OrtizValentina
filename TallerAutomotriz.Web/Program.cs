using Microsoft.AspNetCore.Mvc;
using TallerAutomotriz.Infraestructura;
using TallerAutomotriz.Negocio;
using TallerAutomotriz.Negocio.Seeding;

var builder = WebApplication.CreateBuilder(args);

// Capas obligatorias: Datos + Negocio/Seguridad transversal + Infraestructura de correo
builder.Services.AddBusinessAndSecurityLayer(builder.Configuration);
builder.Services.AddInfrastructureLayer(builder.Configuration);

// Capa de presentación MVC con validación antiforgery automática en peticiones POST/unsafe
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

// Inicialización controlada de roles y administrador inicial (desde configuración segura)
await IdentityDataSeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program { }

