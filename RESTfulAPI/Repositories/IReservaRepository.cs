using System.ComponentModel.DataAnnotations;
using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Contrato de acesso a dados para gestão de reservas na RESTfulAPI.
/// </summary>
public interface IReservaRepository
{
    Task<List<Reserva>> ObterPorClienteAsync(string clienteId);
    Task<Reserva?> ObterPorIdDoClienteAsync(int reservaId, string clienteId);
    Task<ResultadoCriacaoReserva> CriarReservaAsync(string clienteId, CriarReservaDto dto);
}

/// <summary>
/// DTO recebido em POST /api/reservas (compatível com RCLMyHotels.Entities.CriarReservaRequest).
/// </summary>
public class CriarReservaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Indique o hotel ou aparthotel.")]
    public int HotelId { get; set; }

    [Required]
    public DateTime DataCheckIn { get; set; }

    [Required]
    public DateTime DataCheckOut { get; set; }

    public bool PagarAgora { get; set; } = true;

    /// <summary>
    /// Opcional: cartão fictício para teste de pagamento simulado (ex.: 4242... aprova, 4000... recusa).
    /// Nunca é persistido na base de dados.
    /// </summary>
    public string? NumeroCartao { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "A reserva deve incluir pelo menos um alojamento.")]
    public List<ItemReservaDto> Itens { get; set; } = new();
}

public class ItemReservaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Alojamento inválido.")]
    public int AlojamentoId { get; set; }

    [Range(1, 100, ErrorMessage = "A quantidade deve ser entre 1 e 100.")]
    public int Quantidade { get; set; } = 1;
}

public class ResultadoCriacaoReserva
{
    public bool Sucesso { get; set; }
    public int StatusCode { get; set; }
    public string Mensagem { get; set; } = string.Empty;
    public Reserva? Reserva { get; set; }
    public string? ReferenciaPagamento { get; set; }
}
