namespace RCLMyHotels.Data.Interfaces;

/// <summary>
/// Contrato de armazenamento local partilhado entre Web e MAUI:
/// - MyHotelsWeb implementa com ProtectedLocalStorage (browser)
/// - MyHotelsMAUI implementa com SecureStorage.Default (Windows/Android)
/// </summary>
public interface IArmazenamentoLocal
{
    Task<string?> LerAsync(string chave);
    Task GuardarAsync(string chave, string valor);
    Task RemoverAsync(string chave);
}
