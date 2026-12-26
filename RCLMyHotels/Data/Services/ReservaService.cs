using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Entities;

namespace RCLMyHotels.Data.Services;

/// <summary>
/// Implementação de IReservaService partilhada entre Web e MAUI:
/// envia o Token JWT no cabeçalho "Authorization: Bearer <token>" para /api/reservas.
/// </summary>
public class ReservaService : IReservaService
{
    private readonly HttpClient _http;
    private readonly IAuthService _authService;

    public ReservaService(HttpClient http, IAuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    public Task<(bool Sucesso, string Mensagem, int? ReservaId)> CriarReservaAsync(CriarReservaRequest request)
    {
        return CriarReservaComCartaoAsync(request, null);
    }

    /// <summary>
    /// Permite enviar também o número de cartão de teste (4242... / 4000...) para a simulação de pagamento na API.
    /// </summary>
    public async Task<(bool Sucesso, string Mensagem, int? ReservaId)> CriarReservaComCartaoAsync(
        CriarReservaRequest request,
        string? numeroCartao)
    {
        try
        {
            var token = await _authService.ObterTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return (false, "Precisa de iniciar sessão para concluir a reserva.", null);
            }

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/reservas");
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            httpRequest.Content = JsonContent.Create(new
            {
                request.HotelId,
                request.DataCheckIn,
                request.DataCheckOut,
                request.PagarAgora,
                NumeroCartao = numeroCartao,
                request.Itens
            });

            using var response = await _http.SendAsync(httpRequest);
            var corpo = await LerRespostaSeguraAsync<ReservaApiResposta>(response);

            if (response.IsSuccessStatusCode && corpo is not null && corpo.Sucesso)
            {
                return (true, corpo.Mensagem ?? "Reserva criada com sucesso!", corpo.ReservaId);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return (false, "A sua sessão expirou. Por favor inicie sessão novamente.", null);
            }

            return (false, corpo?.Mensagem ?? "Não foi possível concluir a reserva.", null);
        }
        catch (Exception)
        {
            return (false, "Erro de ligação ao servidor. Verifique se a RESTfulAPI está em execução.", null);
        }
    }

    public async Task<List<Reserva>> ObterMinhasReservasAsync()
    {
        try
        {
            var token = await _authService.ObterTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return new List<Reserva>();
            }

            using var httpRequest = new HttpRequestMessage(HttpMethod.Get, "api/reservas/minhas");
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _http.SendAsync(httpRequest);
            if (!response.IsSuccessStatusCode)
            {
                return new List<Reserva>();
            }

            var reservas = await LerRespostaSeguraAsync<List<Reserva>>(response);
            return reservas ?? new List<Reserva>();
        }
        catch (Exception)
        {
            return new List<Reserva>();
        }
    }

    public async Task<Reserva?> ObterPorIdAsync(int reservaId)
    {
        try
        {
            var token = await _authService.ObterTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            using var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"api/reservas/{reservaId}");
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _http.SendAsync(httpRequest);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await LerRespostaSeguraAsync<Reserva>(response);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static async Task<T?> LerRespostaSeguraAsync<T>(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch
        {
            return default;
        }
    }

    private sealed class ReservaApiResposta
    {
        public bool Sucesso { get; set; }
        public string? Mensagem { get; set; }
        public int? ReservaId { get; set; }
        public string? ReferenciaPagamento { get; set; }
    }
}
