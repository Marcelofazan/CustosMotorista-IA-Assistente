using CustosMotorista.App.Services;
using System.Text.Json;

namespace CustosMotorista.App.Views;

public partial class CustosPage : ContentPage
{
    private readonly AssistenteApiService _assistenteService;
    private readonly List<CustoItem> _custos;
    private CancellationTokenSource? _ttsCts;
    private bool _falando = false;
    private bool _carregando = false;

    public CustosPage(AssistenteApiService assistenteService)
    {
        InitializeComponent();
        _assistenteService = assistenteService;

        _custos = new List<CustoItem>
        {
            new("Combustível (Etanol)", "Posto Shell - 45L • 410 km", 184.50m),
            new("Manutenção", "Troca de óleo e filtro", 260.00m),
            new("Combustível (Gasolina)", "Posto Ipiranga - 40L • 520 km", 236.00m),
            new("Pedágio / Estacionamento", "Tag Sem Parar - Semana", 95.30m),
            new("Alimentação na Rota", "Almoços da semana", 170.00m),
            new("Seguro / Parcela", "Rateio semanal do veículo", 300.00m)
        };

        ListaCustos.ItemsSource = _custos;
    }

    private async void OnResumirClicked(object sender, EventArgs e)
    {
        await ExecutarComLoadingAsync(async () =>
        {
            string json = JsonSerializer.Serialize(_custos);
            return await _assistenteService.ObterResumoCustosAsync(json);
        });
    }

    private async void OnAjudaTelaClicked(object sender, EventArgs e)
    {
        if (_carregando)
            return;

        CardRespostaIA.IsVisible = false;
        await Task.Delay(100);

        await ExecutarComLoadingAsync(async () =>
        {
            return await _assistenteService.PedirAjudaDaTelaAsync(
                "Explique se meu custo por km nesta tela está saudável e o que posso melhorar.");
        });
    }

    private async void OnDiagnosticarClicked(object sender, EventArgs e)
    {
        if (_carregando)
            return;

        string tipo = await DisplayActionSheet(
            "O que você deseja analisar?", "Cancelar", null,
            "🧾 Nota Fiscal / Recibo",
            "🚗 Painel / Mecânica");

        if (tipo == "Cancelar" || string.IsNullOrEmpty(tipo))
            return;

        string tipoDiagnostico = tipo.Contains("Nota")
            ? "Nota Fiscal / Recibo"
            : "Painel / Mecânica";

        string acao = await DisplayActionSheet(
            "Como enviar a foto?", "Cancelar", null,
            "📷 Tirar foto agora",
            "🖼️ Escolher da galeria");

        if (acao == "Cancelar" || string.IsNullOrEmpty(acao))
            return;

        FileResult? foto;
        try
        {
            foto = acao.Contains("Tirar")
                ? await MediaPicker.Default.CapturePhotoAsync()
                : await MediaPicker.Default.PickPhotoAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Permissão / Câmera", $"Não foi possível acessar a imagem: {ex.Message}", "OK");
            return;
        }

        if (foto == null)
            return;

        string? observacao = await DisplayPromptAsync(
            "Observação (Opcional)",
            "Quer informar algum detalhe sobre a foto?",
            accept: "Analisar",
            cancel: "Pular",
            placeholder: tipoDiagnostico == "Nota Fiscal / Recibo"
                ? "Ex: Abastecimento etanol"
                : "Ex: Luz acendeu hoje no painel");

        await ExecutarComLoadingAsync(async () =>
        {
            return await _assistenteService.DiagnosticarFotoAsync(
                foto,
                descricao: observacao,
                tipoDiagnostico: tipoDiagnostico);
        });
    }

    private async Task ExecutarComLoadingAsync(Func<Task<string>> acao)
    {
        if (_carregando)
            return;

        try
        {
            _carregando = true;
            _ttsCts?.Cancel(); // Para o áudio anterior se gerar um novo resumo
            Loading.IsRunning = true;

            string resposta = await acao();
            SpanTextoResumo.Text = resposta;
            CardRespostaIA.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Aviso do Assistente", ex.Message, "OK");
        }
        finally
        {
            Loading.IsRunning = false;
            _carregando = false;
        }
    }

    private async void OnOuvirResumoClicked(object? sender, TappedEventArgs e)
    {
        if (_falando)
        {
            _ttsCts?.Cancel();
            return;
        }

        string texto = SpanTextoResumo.Text;
        if (string.IsNullOrWhiteSpace(texto))
            return;

        _ttsCts = new CancellationTokenSource();
        string textoLimpo = texto.Replace("**", "").Replace("*", "").Replace("#", "");

        try
        {
            _falando = true;
            SpanBotaoOuvir.Text = "   [ ⏹️ Parar leitura ]";
            SpanBotaoOuvir.TextColor = Color.FromArgb("#DC2626");

            var locales = await TextToSpeech.Default.GetLocalesAsync();
            var vozPtBr = locales.FirstOrDefault(l =>
                l.Language.StartsWith("pt", StringComparison.OrdinalIgnoreCase));

            await TextToSpeech.Default.SpeakAsync(
                textoLimpo,
                new SpeechOptions { Locale = vozPtBr },
                _ttsCts.Token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            _falando = false;
            SpanBotaoOuvir.Text = "   [ 🔊 Ouvir resumo ]";
            SpanBotaoOuvir.TextColor = Color.FromArgb("#0284C7");
        }
    }

    public record CustoItem(string Categoria, string Detalhe, decimal Valor)
    {
        public string ValorFormatado => $"R$ {Valor:N2}";
    }
}
