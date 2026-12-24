using Microsoft.AspNetCore.Mvc;
using RESTfulAPI.Entities;
using RESTfulAPI.Repositories;

namespace RESTfulAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriasController(ICategoriaRepository categoriaRepository) : ControllerBase
{
    /// <summary>
    /// Lista todas as categorias (ou apenas as categorias principais se apenasPrincipais=true), ordenadas por Ordem.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Categoria>>> ObterTodas([FromQuery] bool apenasPrincipais = false)
    {
        var categorias = await categoriaRepository.ObterTodasAsync(apenasPrincipais);
        return Ok(categorias);
    }

    /// <summary>
    /// Devolve o detalhe de uma categoria e as suas subcategorias.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Categoria>> ObterPorId(int id)
    {
        var categoria = await categoriaRepository.ObterPorIdAsync(id);
        if (categoria is null)
        {
            return NotFound(new { Mensagem = "Categoria não encontrada." });
        }

        return Ok(categoria);
    }
}
