using FiscalDocuments.Application.Results;

namespace FiscalDocuments.Application.Documents;

/// <summary>Os erros de documento que mais de um caso de uso devolve, com código estável (contracts/http.md).</summary>
public static class DocumentErrors
{
    public static Error NotFound { get; } = new(ErrorType.NotFound, "documento.nao_encontrado", "O documento não existe.");

    public static Error StaleVersion { get; } = new(ErrorType.PreconditionFailed, "documento.versao_desatualizada", "A versão informada não é a atual do documento.");

    public static Error Deleted { get; } = new(ErrorType.Gone, "documento.excluido", "O documento foi excluído.");
}
