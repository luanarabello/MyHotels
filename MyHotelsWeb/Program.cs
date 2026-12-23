using Microsoft.AspNetCore.Components.Authorization;
using MyHotelsWeb.Components;
using MyHotelsWeb.Services;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Data.Services;

var builder = WebApplication.CreateBuilder(args);

// Blazor Interactive Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Autorização para <AuthorizeView> e <AuthorizeRouteView>
builder.Services.AddAuthorizationCore();

// HttpClient apontado à RESTfulAPI (lê de appsettings.json -> "Api:BaseUrl")
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7146/";
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

// IMPORTANTE: AddScoped (1 instância por utilizador/sessão — NUNCA Singleton na Web!)
builder.Services.AddScoped<IArmazenamentoLocal, ArmazenamentoNavegador>();
builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICarrinhoService, CarrinhoService>();
builder.Services.AddScoped<IReservaService, ReservaService>();

// Quando a Pessoa A fizer merge do CatalogoService, descomentar a linha abaixo:
// builder.Services.AddScoped<ICatalogoService, CatalogoService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

// AddAdditionalAssemblies permite ao Blazor descobrir as páginas @page dentro da RCLMyHotels!
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(RCLMyHotels.Pages.Login).Assembly);

app.Run();
