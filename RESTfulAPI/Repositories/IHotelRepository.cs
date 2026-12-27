using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

// Contrato de acesso a dados para Hotéis e Aparthoteis no catálogo público da API.
public interface IHotelRepository
{
    Task<List<Hotel>> ObterAtivosAsync(string? localizacao = null, int? estrelas = null, string? tipo = null);
    Task<Hotel?> ObterPorIdAsync(int id);
}
