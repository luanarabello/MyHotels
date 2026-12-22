using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using RCLMyHotels.Data.Interfaces;

namespace RCLMyHotels.Data.Services;

/// <summary>
/// Fornece o estado de autenticação ao Blazor (Web e MAUI) a partir do Token JWT guardado localmente.
/// </summary>
public class JwtAuthStateProvider : AuthenticationStateProvider
{
    public const string ChaveToken = "myhotels_jwt";

    private static readonly AuthenticationState EstadoAnonimo =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly IArmazenamentoLocal _armazenamento;
    private string? _tokenEmMemoria;

    public JwtAuthStateProvider(IArmazenamentoLocal armazenamento)
    {
        _armazenamento = armazenamento;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var token = _tokenEmMemoria ?? await _armazenamento.LerAsync(ChaveToken);
            if (string.IsNullOrWhiteSpace(token))
            {
                return EstadoAnonimo;
            }

            var claims = ExtrairClaimsSeValido(token);
            if (claims.Count == 0)
            {
                // Token expirado ou mal formado -> limpa e trata como anónimo
                _tokenEmMemoria = null;
                await _armazenamento.RemoverAsync(ChaveToken);
                return EstadoAnonimo;
            }

            _tokenEmMemoria = token;
            var identidade = new ClaimsIdentity(claims, authenticationType: "jwt");
            return new AuthenticationState(new ClaimsPrincipal(identidade));
        }
        catch
        {
            return EstadoAnonimo;
        }
    }

    public async Task<string?> ObterTokenValidoAsync()
    {
        var token = _tokenEmMemoria ?? await _armazenamento.LerAsync(ChaveToken);
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        if (ExtrairClaimsSeValido(token).Count == 0)
        {
            _tokenEmMemoria = null;
            await _armazenamento.RemoverAsync(ChaveToken);
            return null;
        }

        _tokenEmMemoria = token;
        return token;
    }

    public void NotificarAutenticacao(string token)
    {
        _tokenEmMemoria = token;
        var claims = ExtrairClaimsSeValido(token);
        var utilizador = claims.Count > 0
            ? new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "jwt"))
            : new ClaimsPrincipal(new ClaimsIdentity());

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(utilizador)));
    }

    public void NotificarLogout()
    {
        _tokenEmMemoria = null;
        NotifyAuthenticationStateChanged(Task.FromResult(EstadoAnonimo));
    }

    /// <summary>
    /// Descodifica o Payload (2.ª parte em Base64Url) do JWT e devolve as Claims se ainda não expirou.
    /// </summary>
    private static List<Claim> ExtrairClaimsSeValido(string jwt)
    {
        var claims = new List<Claim>();
        var partes = jwt.Split('.');
        if (partes.Length != 3)
        {
            return claims;
        }

        try
        {
            var payloadBytes = DescodificarBase64Url(partes[1]);
            using var doc = JsonDocument.Parse(payloadBytes);
            var root = doc.RootElement;

            // Verificar expiração (claim "exp" em segundos Unix)
            if (root.TryGetProperty("exp", out var expProp) && expProp.TryGetInt64(out var expUnix))
            {
                var expiraEm = DateTimeOffset.FromUnixTimeSeconds(expUnix);
                if (expiraEm <= DateTimeOffset.UtcNow)
                {
                    return new List<Claim>();
                }
            }

            foreach (var prop in root.EnumerateObject())
            {
                var tipo = NormalizarTipoClaim(prop.Name);

                if (prop.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        var val = item.GetString();
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            claims.Add(new Claim(tipo, val));
                        }
                    }
                }
                else
                {
                    var val = prop.Value.ToString();
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        claims.Add(new Claim(tipo, val));
                    }
                }
            }
        }
        catch
        {
            return new List<Claim>();
        }

        return claims;
    }

    private static string NormalizarTipoClaim(string nome) => nome switch
    {
        "role" or "roles" => ClaimTypes.Role,
        "unique_name" or "name" => ClaimTypes.Name,
        "email" => ClaimTypes.Email,
        "sub" => ClaimTypes.NameIdentifier,
        _ => nome
    };

    private static byte[] DescodificarBase64Url(string base64Url)
    {
        var base64 = base64Url.Replace('-', '+').Replace('_', '/');
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }
}
