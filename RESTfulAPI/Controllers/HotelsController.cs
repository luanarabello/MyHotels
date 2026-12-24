using Microsoft.AspNetCore.Mvc;
using RESTfulAPI.Entities;
using RESTfulAPI.Repositories;

namespace RESTfulAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HotelsController(IHotelRepository hotelRepository) : ControllerBase
{
    /// <summary>
    /// Lista os hotéis e aparthoteis ativos, com filtros opcionais por localização, estrelas e tipo.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Hotel>>> ObterTodos(
        [FromQuery] string? localizacao = null,
        [FromQuery] int? estrelas = null,
        [FromQuery] string? tipo = null)
    {
        var hoteis = await hotelRepository.ObterAtivosAsync(localizacao, estrelas, tipo);
        return Ok(hoteis);
    }

    /// <summary>
    /// Devolve o detalhe de um hotel ativo e os respetivos alojamentos ativos.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Hotel>> ObterPorId(int id)
    {
        var hotel = await hotelRepository.ObterPorIdAsync(id);
        if (hotel is null)
        {
            return NotFound(new { Mensagem = "Hotel não encontrado." });
        }

        return Ok(hotel);
    }
}
