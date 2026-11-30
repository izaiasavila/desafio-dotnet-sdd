namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>O XML cifrado, com a identificação da chave que o cifrou (ADR 7).</summary>
public sealed record ProtectedContent(string KeyId, byte[] Nonce, byte[] Ciphertext, byte[] Tag);

/// <summary>Cifra e decifra o XML recebido. O identificador do documento é o dado associado da cifra.</summary>
public interface IXmlProtector
{
    ProtectedContent Protect(Guid documentId, byte[] plain);

    byte[] Unprotect(Guid documentId, ProtectedContent content);
}
