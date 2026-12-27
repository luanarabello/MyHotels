namespace RCLMyHotels;

// Configuração centralizada do endereço base da RESTfulAPI (Dev Tunnel e fallback local).
// Ao executar a RESTfulAPI noutro computador com Dev Tunnel, basta atualizar DevTunnelUrl.
public static class ApiConfig
{
    // Endereço público do Dev Tunnel persistente da RESTfulAPI (criado no Visual Studio).
    public const string DevTunnelUrl = "https://f8kwhjm5-7146.uks1.devtunnels.ms/";

    // Endereço local da RESTfulAPI (para execução local sem Dev Tunnel no mesmo computador).
    public const string LocalUrl = "https://localhost:7146/";

    // Endereço ativo utilizado pelos frontends públicos (MyHotelsWeb e MyHotelsMAUI).
    // Caso a RESTfulAPI esteja a correr localmente sem Dev Tunnel ativo, alterar para LocalUrl.
    public const string BaseUrl = DevTunnelUrl;

    // Cria um HttpClient apontado à RESTfulAPI e preparado para Dev Tunnels públicos.
    public static HttpClient CriarHttpClient(string? overrideBaseUrl = null)
    {
        var url = string.IsNullOrWhiteSpace(overrideBaseUrl) ? BaseUrl : overrideBaseUrl;
        var client = new HttpClient { BaseAddress = new Uri(url) };
        client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
        return client;
    }
}
