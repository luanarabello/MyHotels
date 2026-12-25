using System.Net.Http.Json;
using System.Text.Json;
using RCLMyHotels.Data.Interfaces;
using RCLMyHotels.Entities;

namespace RCLMyHotels.Data.Services;

/// <summary>
/// Implementação de ICatalogoService para Web e MAUI: consome os endpoints públicos de catálogo da RESTfulAPI via HttpClient.
/// </summary>
public class CatalogoService : ICatalogoService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;

    public string? UltimoErro { get; private set; }

    public CatalogoService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<Hotel>> ObterHoteisAsync()
    {
        UltimoErro = null;

        try
        {
            var response = await _http.GetAsync("api/hotels");
            if (!response.IsSuccessStatusCode)
            {
                UltimoErro = $"Erro ao carregar hotéis ({(int)response.StatusCode}).";
                return [];
            }

            var hoteis = await response.Content.ReadFromJsonAsync<List<Hotel>>(JsonOptions) ?? [];
            foreach (var hotel in hoteis)
            {
                NormalizarHotel(hotel);
            }

            return hoteis;
        }
        catch (Exception)
        {
            UltimoErro = "Não foi possível ligar à API para carregar os hotéis.";
            return [];
        }
    }

    public async Task<List<Categoria>> ObterCategoriasAsync()
    {
        UltimoErro = null;

        try
        {
            var response = await _http.GetAsync("api/categorias");
            if (!response.IsSuccessStatusCode)
            {
                UltimoErro = $"Erro ao carregar categorias ({(int)response.StatusCode}).";
                return [];
            }

            var categorias = await response.Content.ReadFromJsonAsync<List<Categoria>>(JsonOptions) ?? [];
            foreach (var categoria in categorias)
            {
                NormalizarCategoria(categoria);
            }

            return categorias;
        }
        catch (Exception)
        {
            UltimoErro = "Não foi possível ligar à API para carregar as categorias.";
            return [];
        }
    }

    public async Task<List<Alojamento>> ObterAlojamentosAsync(
        int? hotelId = null,
        int? categoriaId = null,
        int? estrelas = null,
        string? localizacao = null)
    {
        UltimoErro = null;

        var parametros = new List<string>();
        if (hotelId is > 0)
        {
            parametros.Add($"hotelId={hotelId.Value}");
        }

        if (categoriaId is > 0)
        {
            parametros.Add($"categoriaId={categoriaId.Value}");
        }

        if (estrelas is >= 1 and <= 5)
        {
            parametros.Add($"estrelas={estrelas.Value}");
        }

        if (!string.IsNullOrWhiteSpace(localizacao))
        {
            parametros.Add($"localizacao={Uri.EscapeDataString(localizacao.Trim())}");
        }

        var url = parametros.Count > 0
            ? $"api/alojamentos?{string.Join("&", parametros)}"
            : "api/alojamentos";

        try
        {
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                UltimoErro = $"Erro ao carregar alojamentos ({(int)response.StatusCode}).";
                return [];
            }

            var alojamentos = await response.Content.ReadFromJsonAsync<List<Alojamento>>(JsonOptions) ?? [];
            foreach (var alojamento in alojamentos)
            {
                NormalizarAlojamento(alojamento);
            }

            return alojamentos;
        }
        catch (Exception)
        {
            UltimoErro = "Não foi possível ligar à API para carregar os alojamentos.";
            return [];
        }
    }

    public async Task<Alojamento?> ObterDestaqueAsync()
    {
        UltimoErro = null;

        try
        {
            var response = await _http.GetAsync("api/alojamentos/destaque");
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var destaque = await response.Content.ReadFromJsonAsync<Alojamento>(JsonOptions);
            if (destaque is not null)
            {
                NormalizarAlojamento(destaque);
            }

            return destaque;
        }
        catch (Exception)
        {
            UltimoErro = "Não foi possível ligar à API para carregar o destaque.";
            return null;
        }
    }

    public async Task<Alojamento?> ObterAlojamentoPorIdAsync(int id)
    {
        UltimoErro = null;

        try
        {
            var response = await _http.GetAsync($"api/alojamentos/{id}");
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var alojamento = await response.Content.ReadFromJsonAsync<Alojamento>(JsonOptions);
            if (alojamento is not null)
            {
                NormalizarAlojamento(alojamento);
            }

            return alojamento;
        }
        catch (Exception)
        {
            UltimoErro = "Não foi possível ligar à API para carregar o detalhe do alojamento.";
            return null;
        }
    }

    private string? ResolverUrlImagem(string? caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho))
        {
            return null;
        }

        if (Uri.TryCreate(caminho, UriKind.Absolute, out _))
        {
            return caminho;
        }

        if (_http.BaseAddress is null)
        {
            return caminho;
        }

        var relativo = caminho.TrimStart('/');
        return new Uri(_http.BaseAddress, relativo).ToString();
    }

    private void NormalizarHotel(Hotel hotel)
    {
        hotel.Imagem = ResolverUrlImagem(hotel.Imagem);
        foreach (var alojamento in hotel.Alojamentos)
        {
            alojamento.Imagem = ResolverUrlImagem(alojamento.Imagem);
        }
    }

    private void NormalizarCategoria(Categoria categoria)
    {
        categoria.Imagem = ResolverUrlImagem(categoria.Imagem);
        if (categoria.CategoriaPai is not null)
        {
            categoria.CategoriaPai.Imagem = ResolverUrlImagem(categoria.CategoriaPai.Imagem);
        }

        foreach (var sub in categoria.Subcategorias)
        {
            sub.Imagem = ResolverUrlImagem(sub.Imagem);
        }
    }

    private void NormalizarAlojamento(Alojamento alojamento)
    {
        alojamento.Imagem = ResolverUrlImagem(alojamento.Imagem);
        if (alojamento.Hotel is not null)
        {
            alojamento.Hotel.Imagem = ResolverUrlImagem(alojamento.Hotel.Imagem);
        }

        foreach (var categoria in alojamento.Categorias)
        {
            categoria.Imagem = ResolverUrlImagem(categoria.Imagem);
        }
    }
}
