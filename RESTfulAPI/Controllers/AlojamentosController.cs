using Microsoft.AspNetCore.Mvc;
using RESTfulAPI.Entities;
using RESTfulAPI.Repositories;

namespace RESTfulAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AlojamentosController(IAlojamentoRepository alojamentoRepository) : ControllerBase
{
    /// <summary>
    /// Lista alojamentos ativos com filtros opcionais por hotel, categoria (inclui subcategorias), estrelas e localização.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Alojamento>>> ObterTodos(
        [FromQuery] int? hotelId = null,
        [FromQuery] int? categoriaId = null,
        [FromQuery] int? estrelas = null,
        [FromQuery] string? localizacao = null)
    {
        var alojamentos = await alojamentoRepository.ObterAsync(hotelId, categoriaId, estrelas, localizacao);
        return Ok(alojamentos);
    }

    /// <summary>
    /// Devolve um alojamento aleatório em destaque para a página inicial do frontend.
    /// </summary>
    [HttpGet("destaque")]
    public async Task<ActionResult<Alojamento>> ObterDestaque()
    {
        var destaque = await alojamentoRepository.ObterDestaqueAleatorioAsync();
        if (destaque is null)
        {
            return NotFound(new { Mensagem = "Não existem alojamentos ativos para destaque." });
        }

        return Ok(destaque);
    }

    /// <summary>
    /// Devolve o detalhe completo de um alojamento ativo (incluindo hotel, modo de disponibilização e categorias).
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Alojamento>> ObterPorId(int id)
    {
        var alojamento = await alojamentoRepository.ObterPorIdAsync(id);
        if (alojamento is null)
        {
            return NotFound(new { Mensagem = "Alojamento não encontrado." });
        }

        return Ok(alojamento);
    }
}
