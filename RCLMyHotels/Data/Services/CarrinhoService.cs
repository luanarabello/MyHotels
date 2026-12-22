using System.Text.Json;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Entities;

namespace RCLMyHotels.Data.Services;

/// <summary>
/// Implementação de ICarrinhoService partilhada entre Web e MAUI:
/// - Garante a regra de 1 único Hotel/Aparthotel por carrinho/reserva
/// - Dispara OnChange para atualizar a UI automaticamente
/// - Persiste o carrinho no IArmazenamentoLocal (não se perde ao passar pelo Login!)
/// </summary>
public class CarrinhoService : ICarrinhoService
{
    public const string ChaveCarrinho = "myhotels_carrinho";

    private readonly IArmazenamentoLocal _armazenamento;
    private readonly List<ItemCarrinho> _itens = new();
    private bool _inicializado;

    public CarrinhoService(IArmazenamentoLocal armazenamento)
    {
        _armazenamento = armazenamento;
    }

    public event Action? OnChange;

    public IReadOnlyList<ItemCarrinho> Itens => _itens.AsReadOnly();

    public int? HotelIdAtual => _itens.FirstOrDefault()?.Alojamento.HotelId;

    public decimal Total => _itens.Sum(i => i.Subtotal);

    /// <summary>
    /// Restaura os itens guardados localmente (chamar ao iniciar a loja ou o Carrinho/Checkout).
    /// </summary>
    public async Task InicializarAsync()
    {
        if (_inicializado)
        {
            return;
        }

        _inicializado = true;

        try
        {
            var json = await _armazenamento.LerAsync(ChaveCarrinho);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var guardados = JsonSerializer.Deserialize<List<ItemCarrinho>>(json);
                if (guardados is not null && guardados.Count > 0)
                {
                    _itens.Clear();
                    _itens.AddRange(guardados.Where(i => i.Alojamento is not null && i.Quantidade > 0));
                    OnChange?.Invoke();
                }
            }
        }
        catch
        {
            // Se o armazenamento ainda não estiver pronto ou o JSON estiver corrompido, continua com carrinho vazio
        }
    }

    public bool AdicionarItem(Alojamento alojamento, int quantidade = 1)
    {
        if (alojamento is null || quantidade <= 0 || alojamento.HotelId <= 0)
        {
            return false;
        }

        // Regra do enunciado: apenas 1 Hotel/Aparthotel por reserva
        if (_itens.Count > 0 && HotelIdAtual != alojamento.HotelId)
        {
            return false;
        }

        var existente = _itens.FirstOrDefault(i => i.Alojamento.Id == alojamento.Id);
        if (existente is not null)
        {
            var novaQuantidade = existente.Quantidade + quantidade;
            if (alojamento.Stock > 0 && novaQuantidade > alojamento.Stock)
            {
                novaQuantidade = alojamento.Stock;
            }

            existente.Quantidade = novaQuantidade;
            existente.Alojamento = alojamento;
        }
        else
        {
            var qtdFinal = alojamento.Stock > 0 ? Math.Min(quantidade, alojamento.Stock) : quantidade;
            if (qtdFinal <= 0)
            {
                return false;
            }

            _itens.Add(new ItemCarrinho
            {
                Alojamento = alojamento,
                Quantidade = qtdFinal
            });
        }

        NotificarEPersistir();
        return true;
    }

    public void AtualizarQuantidade(int alojamentoId, int quantidade)
    {
        if (quantidade <= 0)
        {
            RemoverItem(alojamentoId);
            return;
        }

        var existente = _itens.FirstOrDefault(i => i.Alojamento.Id == alojamentoId);
        if (existente is null)
        {
            return;
        }

        if (existente.Alojamento.Stock > 0 && quantidade > existente.Alojamento.Stock)
        {
            quantidade = existente.Alojamento.Stock;
        }

        existente.Quantidade = quantidade;
        NotificarEPersistir();
    }

    public void RemoverItem(int alojamentoId)
    {
        var removidos = _itens.RemoveAll(i => i.Alojamento.Id == alojamentoId);
        if (removidos > 0)
        {
            NotificarEPersistir();
        }
    }

    public void Limpar()
    {
        if (_itens.Count == 0)
        {
            return;
        }

        _itens.Clear();
        NotificarEPersistir();
    }

    private void NotificarEPersistir()
    {
        OnChange?.Invoke();
        _ = PersistirAsync();
    }

    private async Task PersistirAsync()
    {
        try
        {
            if (_itens.Count == 0)
            {
                await _armazenamento.RemoverAsync(ChaveCarrinho);
                return;
            }

            var json = JsonSerializer.Serialize(_itens);
            await _armazenamento.GuardarAsync(ChaveCarrinho, json);
        }
        catch
        {
            // Ignora falhas transitórias de armazenamento (ex.: durante pré-renderização)
        }
    }
}
