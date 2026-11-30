namespace FiscalDocuments.Domain.Documents;

/// <summary>A única mudança de status que o sistema aceita: de recebido para revisado (ADR 14).</summary>
public static class DocumentStatusTransition
{
    public static bool IsAllowed(DocumentStatus from, DocumentStatus to) =>
        from == DocumentStatus.Received && to == DocumentStatus.Reviewed;
}
