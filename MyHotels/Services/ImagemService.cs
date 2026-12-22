using Microsoft.AspNetCore.Components.Forms;

namespace MyHotels.Services;

// serviço q q valida, guarda e apaga imagens de hotéis, categorias e alojamentos em wwwroot/img.
public class ImagemService(IWebHostEnvironment env)
{
    public const long TamanhoMaximo = 2 * 1024 * 1024; // 2 MB
    public const string ImagemPlaceholder = "placeholder.svg";

    private static readonly string[] ExtensoesPermitidas = [".jpg", ".jpeg", ".png", ".gif", ".webp"];

    private string PastaImagens => Path.Combine(env.WebRootPath, "img");

    // valida e guarda uma imagem enviada via InputFile em wwwroot/img/ com um nome único
    public async Task<(bool Ok, string? Nome, string? Erro)> GuardarAsync(IBrowserFile ficheiro)
    {
        var extensao = Path.GetExtension(ficheiro.Name).ToLowerInvariant();
        if (!ExtensoesPermitidas.Contains(extensao) || !ficheiro.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return (false, null, "Formato inválido. Utilize ficheiros JPG, PNG, GIF ou WEBP.");
        }

        if (ficheiro.Size > TamanhoMaximo)
        {
            return (false, null, "A imagem não pode ultrapassar 2 MB.");
        }

        Directory.CreateDirectory(PastaImagens);

        // aqui é para nomear ficheiros seguindo uma formatação para evitar ficheiros com nomes iguais
        var nomeFicheiro = $"{Guid.NewGuid():N}{extensao}";
        var caminhoCompleto = Path.Combine(PastaImagens, nomeFicheiro);

        await using var destino = File.Create(caminhoCompleto);
        await using var origem = ficheiro.OpenReadStream(TamanhoMaximo);
        await origem.CopyToAsync(destino);

        return (true, nomeFicheiro, null);
    }

    // apaga uma imagem existente em wwwroot/img/, exceto o placeholder
    public void Apagar(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            return;
        }

        var nomeSeguro = Path.GetFileName(nome);
        if (string.Equals(nomeSeguro, ImagemPlaceholder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var caminho = Path.Combine(PastaImagens, nomeSeguro);
        if (File.Exists(caminho))
        {
            File.Delete(caminho);
        }
    }

    // devolve o caminho relativo (ex.: "img/abc123.jpg") pronto 
    public string ObterUrl(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            return $"img/{ImagemPlaceholder}";
        }

        var nomeSeguro = Path.GetFileName(nome);
        var caminho = Path.Combine(PastaImagens, nomeSeguro);
        return File.Exists(caminho) ? $"img/{nomeSeguro}" : $"img/{ImagemPlaceholder}";
    }
}
