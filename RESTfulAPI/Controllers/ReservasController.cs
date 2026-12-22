using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RESTfulAPI.Entities;
using RESTfulAPI.Repositories;

namespace RESTfulAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReservasController : ControllerBase
{
    private readonly IReservaRepository _reservaRepository;

    public ReservasController(IReservaRepository reservaRepository)
    {
        _reservaRepository = reservaRepository;
    }

    /// <summary>
    /// Devolve o histórico de reservas do cliente autenticado (via Token JWT).
    /// </summary>
    [HttpGet("minhas")]
    public async Task<ActionResult<List<Reserva>>> ObterMinhas()
    {
        var clienteId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(clienteId))
        {
            return Unauthorized();
        }

        var reservas = await _reservaRepository.ObterPorClienteAsync(clienteId);
        return Ok(reservas);
    }

    /// <summary>
    /// Devolve os detalhes de uma reserva específica pertencente ao cliente autenticado.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Reserva>> ObterPorId(int id)
    {
        var clienteId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(clienteId))
        {
            return Unauthorized();
        }

        var reserva = await _reservaRepository.ObterPorIdDoClienteAsync(id, clienteId);
        if (reserva is null)
        {
            return NotFound(new { Mensagem = "Reserva não encontrada." });
        }

        return Ok(reserva);
    }

    /// <summary>
    /// Cria uma nova reserva para o cliente autenticado (valida 1 único hotel, ParaReserva, Stock,
    /// calcula ValorTotal no servidor, simula pagamento e atualiza stocks).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ReservaRespostaDto>> Criar([FromBody] CriarReservaDto dto)
    {
        var clienteId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(clienteId))
        {
            return Unauthorized();
        }

        var resultado = await _reservaRepository.CriarReservaAsync(clienteId, dto);

        var resposta = new ReservaRespostaDto
        {
            Sucesso = resultado.Sucesso,
            Mensagem = resultado.Mensagem,
            ReservaId = resultado.Reserva?.Id,
            ReferenciaPagamento = resultado.ReferenciaPagamento,
            Reserva = resultado.Reserva
        };

        return StatusCode(resultado.StatusCode, resposta);
    }
}

public class ReservaRespostaDto
{
    public bool Sucesso { get; set; }
    public string Mensagem { get; set; } = string.Empty;
    public int? ReservaId { get; set; }
    public string? ReferenciaPagamento { get; set; }
    public Reserva? Reserva { get; set; }
}
