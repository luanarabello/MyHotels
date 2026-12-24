using Microsoft.EntityFrameworkCore;
using RESTfulAPI.Data;
using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Implementação EF Core de ICategoriaRepository.
/// </summary>
public class CategoriaRepository(AppDbContext context) : ICategoriaRepository
{
    public async Task<List<Categoria>> ObterTodasAsync(bool apenasPrincipais = false)
    {
        var query = context.Categorias
            .AsNoTracking()
            .Include(c => c.CategoriaPai)
            .Include(c => c.Subcategorias.OrderBy(s => s.Ordem).ThenBy(s => s.Nome))
            .AsQueryable();

        if (apenasPrincipais)
        {
            query = query.Where(c => c.CategoriaPaiId == null);
        }

        return await query
            .OrderBy(c => c.CategoriaPaiId != null)
            .ThenBy(c => c.Ordem)
            .ThenBy(c => c.Nome)
            .ToListAsync();
    }

    public async Task<Categoria?> ObterPorIdAsync(int id)
    {
        return await context.Categorias
            .AsNoTracking()
            .Include(c => c.CategoriaPai)
            .Include(c => c.Subcategorias.OrderBy(s => s.Ordem).ThenBy(s => s.Nome))
            .FirstOrDefaultAsync(c => c.Id == id);
    }
}
