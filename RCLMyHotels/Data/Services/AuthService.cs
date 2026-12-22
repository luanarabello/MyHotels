using System.Net.Http.Json;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Entities;

namespace RCLMyHotels.Data.Services;

/// <summary>
/// Implementação de IAuthService para Web e MAUI: comunica com /api/auth/* via HttpClient.
/// </summary>
public class AuthService : IAuthService
{
    private readonly HttpClient _http;
    private readonly IArmazenamentoLocal _armazenamento;
    private readonly JwtAuthStateProvider _authStateProvider;

    public AuthService(
        HttpClient http,
        IArmazenamentoLocal armazenamento,
        JwtAuthStateProvider authStateProvider)
    {
        _http = http;
        _armazenamento = armazenamento;
        _authStateProvider = authStateProvider;
    }

    public async Task<AuthResponse> LoginAsync(LoginModel model)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/login", model);
            var resultado = await response.Content.ReadFromJsonAsync<AuthResponse>();

            if (response.IsSuccessStatusCode && resultado is not null && resultado.Sucesso
                && !string.IsNullOrWhiteSpace(resultado.Token))
            {
                await _armazenamento.GuardarAsync(JwtAuthStateProvider.ChaveToken, resultado.Token);
                _authStateProvider.NotificarAutenticacao(resultado.Token);
                return resultado;
            }

            return resultado ?? new AuthResponse
            {
                Sucesso = false,
                Mensagem = "Não foi possível efetuar a autenticação."
            };
        }
        catch (Exception)
        {
            return new AuthResponse
            {
                Sucesso = false,
                Mensagem = "Erro de ligação ao servidor. Verifique se a RESTfulAPI está em execução."
            };
        }
    }

    public async Task<AuthResponse> RegistoClienteAsync(RegistoClienteModel model)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/register", model);
            var resultado = await response.Content.ReadFromJsonAsync<AuthResponse>();

            return resultado ?? new AuthResponse
            {
                Sucesso = response.IsSuccessStatusCode,
                Mensagem = response.IsSuccessStatusCode
                    ? "Registo efetuado com sucesso! A sua conta aguarda aprovação no Backoffice."
                    : "Não foi possível concluir o registo."
            };
        }
        catch (Exception)
        {
            return new AuthResponse
            {
                Sucesso = false,
                Mensagem = "Erro de ligação ao servidor. Verifique se a RESTfulAPI está em execução."
            };
        }
    }

    public async Task LogoutAsync()
    {
        await _armazenamento.RemoverAsync(JwtAuthStateProvider.ChaveToken);
        _authStateProvider.NotificarLogout();
    }

    public Task<string?> ObterTokenAsync()
    {
        return _authStateProvider.ObterTokenValidoAsync();
    }
}
