using Microsoft.EntityFrameworkCore;
using RESTfulAPI.Data;
using RESTfulAPI.Entities;
using RESTfulAPI.Services;

namespace RESTfulAPI.Repositories;

/// <summary>
/// Implementação do contrato IReservaRepository usando EF Core (AppDbContext).
/// </summary>
public class ReservaRepository : IReservaRepository
{
    private readonly AppDbContext _context;
    private readonly PagamentoSimulado _pagamentoSimulado;

    public ReservaRepository(AppDbContext context, PagamentoSimulado pagamentoSimulado)
    {
        _context = context;
        _pagamentoSimulado = pagamentoSimulado;
    }

    public async Task<List<Reserva>> ObterPorClienteAsync(string clienteId)
    {
        return await _context.Reservas
            .Include(r => r.Hotel)
            .Include(r => r.Itens)
                .ThenInclude(i => i.Alojamento)
            .Where(r => r.ClienteId == clienteId)
            .OrderByDescending(r => r.DataReserva)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Reserva?> ObterPorIdDoClienteAsync(int reservaId, string clienteId)
    {
        return await _context.Reservas
            .Include(r => r.Hotel)
            .Include(r => r.Itens)
                .ThenInclude(i => i.Alojamento)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reservaId && r.ClienteId == clienteId);
    }

    public async Task<ResultadoCriacaoReserva> CriarReservaAsync(string clienteId, CriarReservaDto dto)
    {
        // 1. Validar datas
        var checkIn = dto.DataCheckIn.Date;
        var checkOut = dto.DataCheckOut.Date;

        if (checkIn < DateTime.Today)
        {
            return Erro(StatusCodes.Status400BadRequest, "A data de check-in não pode ser anterior a hoje.");
        }

        if (checkOut <= checkIn)
        {
            return Erro(StatusCodes.Status400BadRequest, "A data de check-out deve ser posterior à data de check-in.");
        }

        if (dto.Itens is null || dto.Itens.Count == 0)
        {
            return Erro(StatusCodes.Status400BadRequest, "A reserva deve incluir pelo menos um alojamento.");
        }

        // 2. Validar se o Hotel existe e está ativo
        var hotel = await _context.Hoteis
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == dto.HotelId && h.Ativo);

        if (hotel is null)
        {
            return Erro(StatusCodes.Status400BadRequest, "Hotel/Aparthotel não encontrado ou inativo.");
        }

        // 3. Agrupar itens repetidos (evita contornar validação de stock enviando o mesmo alojamento 2 vezes)
        var quantidadesPorAlojamento = dto.Itens
            .GroupBy(i => i.AlojamentoId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantidade));

        if (quantidadesPorAlojamento.Values.Any(q => q <= 0))
        {
            return Erro(StatusCodes.Status400BadRequest, "Todas as quantidades devem ser superiores a zero.");
        }

        var idsAlojamentos = quantidadesPorAlojamento.Keys.ToList();

        // 4. Carregar alojamentos SEM AsNoTracking() porque vamos descontar o Stock e chamar SaveChangesAsync()!
        var alojamentos = await _context.Alojamentos
            .Include(a => a.ModoDisponibilizacao)
            .Where(a => idsAlojamentos.Contains(a.Id))
            .ToListAsync();

        if (alojamentos.Count != idsAlojamentos.Count)
        {
            return Erro(StatusCodes.Status400BadRequest, "Um ou mais alojamentos indicados não existem.");
        }

        // 5. Validar regras do enunciado em cada alojamento e calcular ValorTotal no servidor
        var noites = Math.Max(1, (checkOut - checkIn).Days);
        decimal valorTotal = 0m;
        var itensReserva = new List<ItemReserva>();

        foreach (var alojamento in alojamentos)
        {
            var quantidade = quantidadesPorAlojamento[alojamento.Id];

            // Regra do enunciado: 1 único hotel/aparthotel por reserva
            if (alojamento.HotelId != dto.HotelId)
            {
                return Erro(
                    StatusCodes.Status400BadRequest,
                    $"O alojamento '{alojamento.Nome}' pertence a outro hotel. Uma reserva só pode incluir alojamentos de um único hotel.");
            }

            // Regra do enunciado: apenas alojamentos ativos, disponíveis e com modo ParaReserva = true
            if (!alojamento.Ativo || !alojamento.Disponivel)
            {
                return Erro(
                    StatusCodes.Status400BadRequest,
                    $"O alojamento '{alojamento.Nome}' não está disponível para reserva.");
            }

            if (alojamento.ModoDisponibilizacao is null || !alojamento.ModoDisponibilizacao.ParaReserva)
            {
                return Erro(
                    StatusCodes.Status400BadRequest,
                    $"O alojamento '{alojamento.Nome}' está configurado apenas para consulta (não permite reserva).");
            }

            if (alojamento.Stock < quantidade)
            {
                return Erro(
                    StatusCodes.Status400BadRequest,
                    $"Stock insuficiente para '{alojamento.Nome}'. Disponível: {alojamento.Stock}.");
            }

            // Preço calculado no servidor a partir do PrecoFinal real da Base de Dados
            valorTotal += alojamento.PrecoFinal * quantidade * noites;

            itensReserva.Add(new ItemReserva
            {
                AlojamentoId = alojamento.Id,
                Quantidade = quantidade,
                PrecoUnitario = alojamento.PrecoFinal
            });
        }

        // 6. Simular pagamento (se PagarAgora = true) ANTES de descontar stock e gravar
        var pago = false;
        string? referenciaPagamento = null;

        if (dto.PagarAgora)
        {
            var resultadoPagamento = _pagamentoSimulado.Processar(valorTotal, dto.NumeroCartao);
            if (!resultadoPagamento.Aprovado)
            {
                return Erro(StatusCodes.Status402PaymentRequired, resultadoPagamento.Mensagem);
            }

            pago = true;
            referenciaPagamento = resultadoPagamento.Referencia;
        }

        // 7. Descontar stock dos alojamentos (o EF Core está a fazer tracking deles!)
        foreach (var alojamento in alojamentos)
        {
            var quantidade = quantidadesPorAlojamento[alojamento.Id];
            alojamento.Stock -= quantidade;
            if (alojamento.Stock <= 0)
            {
                alojamento.Stock = 0;
                alojamento.Disponivel = false;
            }
        }

        // 8. Criar e gravar a Reserva + Itens numa única operação atómica na BD
        var novaReserva = new Reserva
        {
            DataReserva = DateTime.UtcNow,
            DataCheckIn = checkIn,
            DataCheckOut = checkOut,
            Estado = "Pendente",
            Pago = pago,
            ValorTotal = valorTotal,
            ClienteId = clienteId,
            HotelId = dto.HotelId,
            Itens = itensReserva
        };

        _context.Reservas.Add(novaReserva);
        await _context.SaveChangesAsync();

        // Recarregar a reserva criada com Hotel e Alojamentos incluídos para devolver completa no JSON
        var reservaCompleta = await ObterPorIdDoClienteAsync(novaReserva.Id, clienteId);

        return new ResultadoCriacaoReserva
        {
            Sucesso = true,
            StatusCode = StatusCodes.Status201Created,
            Mensagem = pago
                ? $"Reserva #{novaReserva.Id} criada e paga com sucesso (Ref.: {referenciaPagamento})."
                : $"Reserva #{novaReserva.Id} criada com sucesso (pagamento pendente).",
            Reserva = reservaCompleta ?? novaReserva,
            ReferenciaPagamento = referenciaPagamento
        };
    }

    private static ResultadoCriacaoReserva Erro(int statusCode, string mensagem) => new()
    {
        Sucesso = false,
        StatusCode = statusCode,
        Mensagem = mensagem
    };
}
