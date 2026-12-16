using System.Net.Http.Json;
using System.Text.Json;

namespace CustosMotorista.App.Services;

public class AssistenteApiService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AssistenteApiService(HttpClient http)
    {
        _http = http;
    }

    public async Task<string> ObterResumoCustosAsync(string dadosJson)
    {
        var response = await _http.PostAsJsonAsync(
            "api/assistente/resumir-custos",
            new { DadosCustosJson = dadosJson });

        return await ProcessarRespostaAsync(response, "Sem resposta.");
    }

    public async Task<string> PedirAjudaDaTelaAsync(string pergunta)
    {
        if (!Screenshot.Default.IsCaptureSupported)
            return "Captura de tela indisponível neste dispositivo.";

        IScreenshotResult captura = await Screenshot.Default.CaptureAsync();
        using MemoryStream ms = new();
        await captura.CopyToAsync(ms, ScreenshotFormat.Png);
        string base64 = Convert.ToBase64String(ms.ToArray());

        var response = await _http.PostAsJsonAsync("api/assistente/ajuda-tela", new
        {
            PerguntaUsuario = pergunta,
            ImagemBase64 = base64
        });

        return await ProcessarRespostaAsync(response, "Não foi possível analisar a tela.");
    }

    public async Task<string> DiagnosticarFotoAsync(
        FileResult foto,
        string? descricao = null,
        string tipoDiagnostico = "Painel / Mecânica")
    {
        using Stream stream = await foto.OpenReadAsync();
        using MemoryStream ms = new();
        await stream.CopyToAsync(ms);
        string base64 = Convert.ToBase64String(ms.ToArray());

        var response = await _http.PostAsJsonAsync("api/assistente/diagnosticar", new
        {
            ImagemBase64 = base64,
            DescricaoProblema = descricao,
            TipoDiagnostico = tipoDiagnostico
        });

        return await ProcessarRespostaAsync(response, "Não foi possível gerar o diagnóstico.");
    }

    private static async Task<string> ProcessarRespostaAsync(HttpResponseMessage response, string mensagemPadrao)
    {
        string conteudo = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            // Tenta extrair a propriedade "resposta" enviada pelo AssistenteController
            try
            {
                var erroDto = JsonSerializer.Deserialize<AssistenteDto>(conteudo, _jsonOptions);
                if (!string.IsNullOrWhiteSpace(erroDto?.Resposta))
                    throw new Exception(erroDto.Resposta);
            }
            catch (JsonException) { }

            // Se for um 404 de rota não encontrada no servidor, mostra a URL chamada
            throw new Exception($"Status {(int)response.StatusCode} ({response.RequestMessage?.RequestUri}): {conteudo}");
        }

        var resultado = JsonSerializer.Deserialize<AssistenteDto>(conteudo, _jsonOptions);
        return resultado?.Resposta ?? mensagemPadrao;
    }

    private record AssistenteDto(string Resposta);
}
