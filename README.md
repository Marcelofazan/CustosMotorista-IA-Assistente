
## 🤖 CustosMotorista-IA-Assistente
Assistente inteligente multimodal (texto, visão computacional e voz) para motoristas de aplicativo e caminhoneiros, desenvolvido em **.NET MAUI 10** com API em **C# ASP.NET Core** integrada ao **Google Gemini** via SDK OpenAI.

#### 🎨 Aqui está uma demonstração do projeto
<img width="700" height="350" alt="AssistenteIAGemini" src="https://github.com/user-attachments/assets/5d37cf97-dcd0-4357-94b1-2a5e5d07c219" />

#### 💬 Requisitos do Projeto
- Conta no **Google AI Studio** para geração da chave de API gratuita (`Gemini:ApiKey`).
- .NET SDK instalado (Backend e .NET MAUI).
- Permissões de Câmera e Galeria configuradas no `AndroidManifest.xml` / `Info.plist`.

## 📁 Backend (API)

#### 📋 O que você vai ver nesse Projeto

| Tecnologia | Descrição |
|-----------|------------|
| **ASP.NET Core Web API** | Exposição dos endpoints RESTful para consumo do aplicativo móvel |
| **OpenAI SDK (.NET)** | Cliente oficial utilizado para conectar ao endpoint compatível do Google Gemini (`v1beta/openai/`) |
| **Google Gemini (`gemini-3.5-flash-lite`)** | Modelo de IA multimodal responsável pela análise financeira, leitura de imagens e diagnóstico mecânico |
| **Visão Computacional (Base64)** | Processamento de imagens enviadas via Data URI (`image/png` e `image/jpeg`) para leitura de telas, notas fiscais e painéis |
| **Tratamento de Rate Limit (HTTP 429)** | Captura de exceções (`ClientResultException`) para informar limites de requisições de forma amigável ao usuário |

#### 🔄 Executar a aplicação

```bash
cd CustosMotorista.Api
dotnet restore
dotnet run
```
A API ficará disponível em **http://localhost:5000/swagger/index.html** (ou na porta configurada no seu `launchSettings.json`).

#### ⚙️ Configuração - Google Gemini

1- Acesse o [Google AI Studio](https://google.com) e gere sua **API Key**.

2- Abra o arquivo **appsettings.json** (ou **appsettings.Development.json**) no projeto da API e adicione sua chave:

```json
{
  "Gemini": {
    "ApiKey": "[SUA_CHAVE_GEMINI]"
  }
}
```

#### ➡️ Fluxo de uma requisição (Backend)
```
Use o código com cuidado.
HTTP POST Request (/api/assistente/...)
└─► AssistenteController              (API)
├─► ResumirCustos()             → Prompt financeiro (Texto)
├─► AjudaTela()                 → Análise de Screenshot (Visão + Texto)
└─► Diagnosticar()              → Leitura de Nota Fiscal ou Painel (Visão + Texto)
└─► ExecutarChamadaIAAsync()
└─► ChatClient (OpenAI SDK) ──► Google Gemini API (v1beta/openai/)
```

## 📁 Frontend (.NET MAUI)

#### 📋 O que você vai ver nesse Projeto

| Tecnologia | Descrição |
|-----------|------------|
| **.NET MAUI (Code-Behind)** | Interface nativa multiplataforma estruturada de forma direta, limpa e sem camadas complexas |
| **TextToSpeech (Voz Nativa)** | Síntese de voz em `pt-BR` com suporte a cancelamento (`CancellationTokenSource`) para ouvir os resumos enquanto dirige |
| **Screenshot API** | Captura instantânea da tela atual do aplicativo para suporte contextual com IA |
| **MediaPicker API** | Acesso nativo à câmera e galeria do dispositivo para envio de fotos de recibos e luzes do painel |
| **HttpClient & System.Text.Json** | Comunicação assíncrona com a API e desserialização tipada de respostas e erros |

#### 🔄 Executar a aplicação

```bash
cd MauiApp1
dotnet restore
dotnet build -t:Run -f net10.0-android


#### Fluxo de dados (App)
```
CustosPage.xaml.cs
├─ OnResumirClicked()      → Serializa custos JSON   → AssistenteApiService.ObterResumoCustosAsync()
├─ OnAjudaTelaClicked()    → Screenshot.CaptureAsync → AssistenteApiService.PedirAjudaDaTelaAsync()
├─ OnDiagnosticarClicked() → MediaPicker (Foto)      → AssistenteApiService.DiagnosticarFotoAsync()
└─ OnOuvirResumoClicked()  → Limpa Markdown          → TextToSpeech.Default.SpeakAsync() (Áudio PT-BR)
```
