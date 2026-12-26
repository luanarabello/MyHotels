using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using MyHotelsMAUI.Services;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Data.Services;

namespace MyHotelsMAUI;

public static class MauiProgram
{
    // Em Windows usa localhost; ao testar num telemóvel/emulador Android, substituir pelo URL do Dev Tunnel da RESTfulAPI!
    // Exemplo: "https://xxxx-7146.uks1.devtunnels.ms/"
    public const string ApiBaseUrl = "https://localhost:7146/";

    public static MauiApp CreateMauiApp()
    {
        var culturaPt = new CultureInfo("pt-PT");
        CultureInfo.DefaultThreadCurrentCulture = culturaPt;
        CultureInfo.DefaultThreadCurrentUICulture = culturaPt;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

        // Autorização para <AuthorizeView> e <AuthorizeRouteView>
        builder.Services.AddAuthorizationCore();

        // HttpClient apontado à RESTfulAPI
        builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new Uri(ApiBaseUrl) });

        // Em MAUI só existe 1 utilizador no dispositivo -> AddSingleton mantém login e carrinho vivos entre páginas!
        builder.Services.AddSingleton<IArmazenamentoLocal, ArmazenamentoMaui>();
        builder.Services.AddSingleton<JwtAuthStateProvider>();
        builder.Services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());

        builder.Services.AddSingleton<IAuthService, AuthService>();
        builder.Services.AddSingleton<ICarrinhoService, CarrinhoService>();
        builder.Services.AddSingleton<IReservaService, ReservaService>();
        builder.Services.AddSingleton<ICatalogoService, CatalogoService>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
