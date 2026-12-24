using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Contrato de acesso a dados para Categorias e Subcategorias do catálogo.
/// </summary>
public interface ICategoriaRepository
{
    Task<List<Categoria>> ObterTodasAsync(bool apenasPrincipais = false);
    Task<Categoria?> ObterPorIdAsync(int id);
}
