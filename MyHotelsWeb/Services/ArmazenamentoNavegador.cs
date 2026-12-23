using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using RCLMyHotels.Data.Interfaces;

namespace MyHotelsWeb.Services;

/// <summary>
/// Implementação de IArmazenamentoLocal para o browser (MyHotelsWeb):
/// usa ProtectedLocalStorage para guardar o Token JWT e o Carrinho cifrados no localStorage.
/// </summary>
public class ArmazenamentoNavegador : IArmazenamentoLocal
{
    private readonly ProtectedLocalStorage _storage;

    public ArmazenamentoNavegador(ProtectedLocalStorage storage)
    {
        _storage = storage;
    }

    public async Task<string?> LerAsync(string chave)
    {
        try
        {
            var resultado = await _storage.GetAsync<string>(chave);
            return resultado.Success ? resultado.Value : null;
        }
        catch
        {
            // Se o valor estiver corrompido ou a chave de proteção tiver mudado, devolve null em segurança
            return null;
        }
    }

    public async Task GuardarAsync(string chave, string valor)
    {
        await _storage.SetAsync(chave, valor);
    }

    public async Task RemoverAsync(string chave)
    {
        await _storage.DeleteAsync(chave);
    }
}
