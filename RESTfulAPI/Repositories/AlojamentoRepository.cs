using Microsoft.EntityFrameworkCore;
using RESTfulAPI.Data;
using RESTfulAPI.Entities;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Implementação EF Core de IAlojamentoRepository com suporte a filtros hierárquicos de categoria e destaque aleatório.
/// </summary>
public class AlojamentoRepository(AppDbContext context) : IAlojamentoRepository
{
    public async Task<List<Alojamento>> ObterAsync(
        int? hotelId = null,
        int? categoriaId = null,
        int? estrelas = null,
        string? localizacao = null)
    {
        var query = context.Alojamentos
            .AsNoTracking()
            .Include(a => a.Hotel)
            .Include(a => a.ModoDisponibilizacao)
            .Include(a => a.Categorias)
            .Where(a => a.Ativo && a.Hotel != null && a.Hotel.Ativo);

        if (hotelId is > 0)
        {
            query = query.Where(a => a.HotelId == hotelId.Value);
        }

        if (categoriaId is > 0)
        {
            // Se filtrar por uma categoria pai (ex.: Quartos), inclui também todas as suas subcategorias.
            var categoriasIds = await ObterIdsCategoriaEDescendentesAsync(categoriaId.Value);
            query = query.Where(a => a.Categorias.Any(c => categoriasIds.Contains(c.Id)));
        }

        if (estrelas is >= 1 and <= 5)
        {
            query = query.Where(a => a.Hotel != null && a.Hotel.Estrelas == estrelas.Value);
        }

        if (!string.IsNullOrWhiteSpace(localizacao))
        {
            var termo = localizacao.Trim();
            query = query.Where(a => a.Hotel != null && a.Hotel.Localizacao.Contains(termo));
        }

        return await query
            .OrderBy(a => a.Hotel != null ? a.Hotel.Nome : string.Empty)
            .ThenBy(a => a.Nome)
            .ToListAsync();
    }

    public async Task<Alojamento?> ObterPorIdAsync(int id)
    {
        return await context.Alojamentos
            .AsNoTracking()
            .Include(a => a.Hotel)
            .Include(a => a.ModoDisponibilizacao)
            .Include(a => a.Categorias)
            .FirstOrDefaultAsync(a => a.Id == id && a.Ativo && a.Hotel != null && a.Hotel.Ativo);
    }

    public async Task<Alojamento?> ObterDestaqueAleatorioAsync()
    {
        var queryBase = context.Alojamentos
            .AsNoTracking()
            .Include(a => a.Hotel)
            .Include(a => a.ModoDisponibilizacao)
            .Include(a => a.Categorias)
            .Where(a => a.Ativo && a.Hotel != null && a.Hotel.Ativo);

        // Prioriza alojamentos disponíveis para reserva e com stock positivo
        var queryReservaveis = queryBase.Where(a =>
            a.Disponivel &&
            a.Stock > 0 &&
            a.ModoDisponibilizacao != null &&
            a.ModoDisponibilizacao.ParaReserva);

        var total = await queryReservaveis.CountAsync();
        var queryEscolhida = total > 0 ? queryReservaveis : queryBase;

        if (total == 0)
        {
            total = await queryEscolhida.CountAsync();
        }

        if (total == 0)
        {
            return null;
        }

        var indiceAleatorio = Random.Shared.Next(total);
        return await queryEscolhida
            .OrderBy(a => a.Id)
            .Skip(indiceAleatorio)
            .FirstOrDefaultAsync();
    }

    private async Task<HashSet<int>> ObterIdsCategoriaEDescendentesAsync(int categoriaId)
    {
        var todas = await context.Categorias
            .AsNoTracking()
            .Select(c => new { c.Id, c.CategoriaPaiId })
            .ToListAsync();

        var ids = new HashSet<int> { categoriaId };
        var fila = new Queue<int>();
        fila.Enqueue(categoriaId);

        while (fila.Count > 0)
        {
            var atual = fila.Dequeue();
            foreach (var sub in todas.Where(c => c.CategoriaPaiId == atual))
            {
                if (ids.Add(sub.Id))
                {
                    fila.Enqueue(sub.Id);
                }
            }
        }

        return ids;
    }
}
