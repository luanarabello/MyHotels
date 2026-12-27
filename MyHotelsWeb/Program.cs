using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;
using MyHotelsWeb.Components;
using MyHotelsWeb.Services;
using RCLMyHotels;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Data.Services;

var builder = WebApplication.CreateBuilder(args);

// Cultura pt-PT (moeda em euros, vírgula decimal, datas dd/MM/yyyy)
var culturaPt = new CultureInfo("pt-PT");
CultureInfo.DefaultThreadCurrentCulture = culturaPt;
CultureInfo.DefaultThreadCurrentUICulture = culturaPt;

// Blazor Interactive Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Autorização para <AuthorizeView> e <AuthorizeRouteView>
builder.Services.AddAuthorizationCore();

// HttpClient apontado à RESTfulAPI via RCLMyHotels.ApiConfig (Dev Tunnel), com possibilidade de override em appsettings.json
var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
builder.Services.AddScoped(_ => ApiConfig.CriarHttpClient(apiBaseUrl));

// IMPORTANTE: AddScoped (1 instância por utilizador/sessão — NUNCA Singleton na Web!)
builder.Services.AddScoped<IArmazenamentoLocal, ArmazenamentoNavegador>();
builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICarrinhoService, CarrinhoService>();
builder.Services.AddScoped<IReservaService, ReservaService>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();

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
