namespace RESTfulAPI.Services;

/// <summary>
/// Resultado devolvido pelo simulador de pagamento (nunca guarda dados do cartão).
/// </summary>
public class ResultadoPagamento
{
    public bool Aprovado { get; set; }
    public string Mensagem { get; set; } = string.Empty;
    public string? Referencia { get; set; }
}

/// <summary>
/// Simulador de pagamento para testes (padrão Frutilândia):
/// - Sem cartão ou "4242 4242 4242 4242" => Aprovado (gera referência SIM-...)
/// - "4000 0000 0000 0002" => Recusado (HTTP 402 Payment Required)
/// </summary>
public class PagamentoSimulado
{
    public const string CartaoAprovado = "4242424242424242";
    public const string CartaoRecusado = "4000000000000002";

    public ResultadoPagamento Processar(decimal valor, string? numeroCartao)
    {
        if (valor <= 0)
        {
            return new ResultadoPagamento
            {
                Aprovado = false,
                Mensagem = "O valor do pagamento deve ser superior a zero."
            };
        }

        // Se o cliente não enviou número de cartão (ex.: chamada simples com PagarAgora = true), aprova em modo simulado.
        if (string.IsNullOrWhiteSpace(numeroCartao))
        {
            return Aprovar();
        }

        // Limpa espaços e hífenes (ex.: "4242 4242 4242 4242" -> "4242424242424242")
        var digitos = numeroCartao.Replace(" ", "").Replace("-", "").Trim();

        if (digitos == CartaoRecusado)
        {
            return new ResultadoPagamento
            {
                Aprovado = false,
                Mensagem = "Pagamento recusado pelo emissor do cartão (cartão de teste recusado)."
            };
        }

        if (digitos == CartaoAprovado)
        {
            return Aprovar();
        }

        // Validação básica para qualquer outro cartão fictício: 13 a 19 dígitos numéricos
        if (digitos.Length < 13 || digitos.Length > 19 || !digitos.All(char.IsDigit))
        {
            return new ResultadoPagamento
            {
                Aprovado = false,
                Mensagem = "Número de cartão inválido. Para testes use 4242 4242 4242 4242 (aprovado) ou 4000 0000 0000 0002 (recusado)."
            };
        }

        return Aprovar();
    }

    private static ResultadoPagamento Aprovar()
    {
        var codigo = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return new ResultadoPagamento
        {
            Aprovado = true,
            Mensagem = "Pagamento simulado aprovado com sucesso.",
            Referencia = $"SIM-{DateTime.UtcNow:yyyyMMdd}-{codigo}"
        };
    }
}
