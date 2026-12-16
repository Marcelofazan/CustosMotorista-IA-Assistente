namespace CustosMotorista.Api.DTOs;

public record ResumoCustosRequest(string DadosCustosJson);
public record AjudaTelaRequest(string PerguntaUsuario, string ImagemBase64);
public record AssistenteResponse(string Resposta);
public record DiagnosticarRequest( string ImagemBase64, string? DescricaoProblema = null, string TipoDiagnostico = "Painel / Mecânica" );