using RCLMyHotels.Data.Interfaces;

namespace MyHotelsMAUI.Services;

/// <summary>
/// Implementação de IArmazenamentoLocal para dispositivos nativos (Windows e Android):
/// usa SecureStorage.Default (cofre seguro nativo do sistema operativo) com fallback seguro para Preferences.
/// </summary>
public class ArmazenamentoMaui : IArmazenamentoLocal
{
    public async Task<string?> LerAsync(string chave)
    {
        try
        {
            return await SecureStorage.Default.GetAsync(chave);
        }
        catch
        {
            return Preferences.Default.ContainsKey(chave)
                ? Preferences.Default.Get<string?>(chave, null)
                : null;
        }
    }

    public async Task GuardarAsync(string chave, string valor)
    {
        try
        {
            await SecureStorage.Default.SetAsync(chave, valor);
        }
        catch
        {
            Preferences.Default.Set(chave, valor);
        }
    }

    public Task RemoverAsync(string chave)
    {
        try
        {
            SecureStorage.Default.Remove(chave);
        }
        catch
        {
            // Ignora se a chave não existir no cofre seguro
        }

        Preferences.Default.Remove(chave);
        return Task.CompletedTask;
    }
}
