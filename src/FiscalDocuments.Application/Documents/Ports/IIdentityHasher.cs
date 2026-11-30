namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>O valor de busca do que pode conter CPF: igualdade apenas, sem revelar o número (ADR 8).</summary>
public interface IIdentityHasher
{
    byte[] HashAccessKey(string normalizedKey);

    byte[] HashParty(string normalizedDocument);
}
