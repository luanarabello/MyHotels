using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Contrato de acesso a dados para Alojamentos (pesquisa com filtros, detalhe e destaque aleatório).
/// </summary>
public interface IAlojamentoRepository
{
    Task<List<Alojamento>> ObterAsync(
        int? hotelId = null,
        int? categoriaId = null,
        int? estrelas = null,
        string? localizacao = null);

    Task<Alojamento?> ObterPorIdAsync(int id);

    Task<Alojamento?> ObterDestaqueAleatorioAsync();
}
