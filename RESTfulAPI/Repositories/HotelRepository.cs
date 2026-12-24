using Microsoft.EntityFrameworkCore;
using RESTfulAPI.Data;
using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Implementação EF Core de IHotelRepository.
/// </summary>
public class HotelRepository(AppDbContext context) : IHotelRepository
{
    public async Task<List<Hotel>> ObterAtivosAsync(string? localizacao = null, int? estrelas = null, string? tipo = null)
    {
        var query = context.Hoteis
            .AsNoTracking()
            .Where(h => h.Ativo);

        if (!string.IsNullOrWhiteSpace(localizacao))
        {
            var termo = localizacao.Trim();
            query = query.Where(h => h.Localizacao.Contains(termo));
        }

        if (estrelas is >= 1 and <= 5)
        {
            query = query.Where(h => h.Estrelas == estrelas.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            var tipoFiltro = tipo.Trim();
            query = query.Where(h => h.Tipo == tipoFiltro);
        }

        return await query
            .OrderByDescending(h => h.Estrelas)
            .ThenBy(h => h.Nome)
            .ToListAsync();
    }

    public async Task<Hotel?> ObterPorIdAsync(int id)
    {
        return await context.Hoteis
            .AsNoTracking()
            .Include(h => h.Alojamentos.Where(a => a.Ativo))
                .ThenInclude(a => a.ModoDisponibilizacao)
            .Include(h => h.Alojamentos.Where(a => a.Ativo))
                .ThenInclude(a => a.Categorias)
            .FirstOrDefaultAsync(h => h.Id == id && h.Ativo);
    }
}
