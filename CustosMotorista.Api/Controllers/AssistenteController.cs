using CustosMotorista.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace CustosMotorista.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssistenteController : ControllerBase
{
    private readonly OpenAIClientOptions _geminiOptions;
    private readonly ApiKeyCredential _credential;

    public AssistenteController(IConfiguration configuration)
    {
        var uriBuilder = new UriBuilder
        {
            Scheme = "https",
            Host = string.Concat("generativelanguage", ".", "googleapis", ".", "com"),
            Path = "v1beta/openai/"
        };

        _geminiOptions = new OpenAIClientOptions
        {
            Endpoint = uriBuilder.Uri
        };

        string apiKey = configuration["Gemini:ApiKey"]
            ?? throw new InvalidOperationException("Chave Gemini:ApiKey não configurada.");

        _credential = new ApiKeyCredential(apiKey);
    }

    // 1. Resumo de custos (Texto)
    [HttpPost("resumir-custos")]
    public async Task<ActionResult<AssistenteResponse>> ResumirCustos([FromBody] ResumoCustosRequest request)
    {
        var mensagens = new List<ChatMessage>
        {
            new SystemChatMessage(
                "Você é um assistente financeiro para motoristas de aplicativo/caminhão. " +
                "Analise os lançamentos e gere um resumo direto em 3 tópicos: " +
                "1) Maior vilão de gastos, 2) Custo médio por km/dia, 3) Uma dica prática de economia."),
            new UserChatMessage($"Lançamentos do período: {request.DadosCustosJson}")
        };

        return await ExecutarChamadaIAAsync(mensagens);
    }

    // 2. Ajuda na tela (Visão + Texto)
    [HttpPost("ajuda-tela")]
    public async Task<ActionResult<AssistenteResponse>> AjudaTela([FromBody] AjudaTelaRequest request)
    {
        var imageUri = new Uri($"data:image/png;base64,{request.ImagemBase64}");

        var mensagens = new List<ChatMessage>
        {
            new SystemChatMessage(
                "Você é o suporte integrado de um app de custos para motoristas. " +
                "Observe a captura de tela do usuário, identifique os valores ou campos exibidos e responda de forma curta e prática."),
            new UserChatMessage(
                ChatMessageContentPart.CreateTextPart(request.PerguntaUsuario),
                ChatMessageContentPart.CreateImagePart(imageUri)
            )
        };

        return await ExecutarChamadaIAAsync(mensagens);
    }

    // 3. Diagnosticar foto (Luz do painel, avaria ou nota fiscal)
    [HttpPost("diagnosticar")]
    public async Task<ActionResult<AssistenteResponse>> Diagnosticar([FromBody] DiagnosticarRequest request)
    {
        var imageUri = new Uri($"data:image/jpeg;base64,{request.ImagemBase64}");

        string instrucaoSistema = request.TipoDiagnostico == "Nota Fiscal / Recibo"
            ? "Você é um assistente contábil para motoristas. Extraia da imagem de forma direta: 1) Estabelecimento, 2) Data, 3) Valor total e 4) Categoria de gasto sugerida (Combustível, Manutenção, Alimentação ou Pedágio)."
            : "Você é um mecânico especialista automotivo. Analise a foto (luz do painel, peça ou problema), explique o que significa de forma simples, indique o nível de urgência (Baixo, Médio ou Pare o veículo imediatamente) e dê uma orientação prática.";

        string textoUsuario = string.IsNullOrWhiteSpace(request.DescricaoProblema)
            ? "Analise esta imagem e me dê o diagnóstico."
            : $"Observação do motorista: {request.DescricaoProblema}";

        var mensagens = new List<ChatMessage>
        {
            new SystemChatMessage(instrucaoSistema),
            new UserChatMessage(
                ChatMessageContentPart.CreateTextPart(textoUsuario),
                ChatMessageContentPart.CreateImagePart(imageUri)
            )
        };

        return await ExecutarChamadaIAAsync(mensagens);
    }

    private async Task<ActionResult<AssistenteResponse>> ExecutarChamadaIAAsync(List<ChatMessage> mensagens)
    {
        try
        {
            // Teste com gemini-2.5-flash (se der 404 de modelo, troque para gemini-2.0-flash)
            var client = new ChatClient("gemini-3.5-flash-lite", _credential, _geminiOptions);
            ChatCompletion result = await client.CompleteChatAsync(mensagens);

            string resposta = result.Content.Count > 0
                ? result.Content[0].Text
                : "Não foi possível gerar uma resposta no momento.";

            return Ok(new AssistenteResponse(resposta));
        }
        catch (ClientResultException ex) when (ex.Status == 429)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new AssistenteResponse(
                "O assistente está com muitos acessos agora. Aguarde cerca de 1 minuto e tente novamente."
            ));
        }
        catch (ClientResultException ex)
        {
            // Extrai o detalhe exato retornado pelo servidor do Google
            string detalheGoogle = ex.GetRawResponse()?.Content?.ToString() ?? ex.Message;

            return StatusCode(ex.Status, new AssistenteResponse(
                $"Erro Gemini ({ex.Status}) | URL: {_geminiOptions.Endpoint} | Detalhe: {detalheGoogle}"
            ));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new AssistenteResponse(
                $"Falha interna: {ex.Message}"
            ));
        }
    }
}
