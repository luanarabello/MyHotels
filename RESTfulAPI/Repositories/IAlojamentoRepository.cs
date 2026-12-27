using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

// Contrato de acesso a dados para Alojamentos (pesquisa com filtros, detalhe e destaque aleatório).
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
