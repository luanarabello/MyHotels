using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Contrato de acesso a dados para Hotéis e Aparthoteis no catálogo público da API.
/// </summary>
public interface IHotelRepository
{
    Task<List<Hotel>> ObterAtivosAsync(string? localizacao = null, int? estrelas = null, string? tipo = null);
    Task<Hotel?> ObterPorIdAsync(int id);
}
