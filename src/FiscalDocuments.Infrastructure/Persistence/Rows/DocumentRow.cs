namespace FiscalDocuments.Infrastructure.Persistence.Rows;

/// <summary>A linha da tabela <c>documents</c>. Os campos seguem o <c>data-model.md</c>.</summary>
public sealed class DocumentRow
{
    public Guid Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public byte[] AccessKeyHash { get; set; } = [];

    public string AccessKey { get; set; } = string.Empty;

    public string Number { get; set; } = string.Empty;

    public string Series { get; set; } = string.Empty;

    public DateTimeOffset IssuedAt { get; set; }

    public DateOnly IssueDate { get; set; }

    public byte[] IssuerDocumentHash { get; set; } = [];

    public string IssuerDocument { get; set; } = string.Empty;

    public string IssuerUf { get; set; } = string.Empty;

    public byte[]? RecipientDocumentHash { get; set; }

    public string? RecipientDocument { get; set; }

    public decimal TotalAmount { get; set; }

    public byte[] ContentSha256 { get; set; } = [];

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset ReceivedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>A coluna de sistema <c>xmin</c> do PostgreSQL: muda a cada <c>UPDATE</c> da linha.</summary>
    public uint Version { get; set; }

    public DocumentContentRow? Content { get; set; }
}

/// <summary>A linha da tabela <c>document_contents</c>: o XML cifrado.</summary>
public sealed class DocumentContentRow
{
    public Guid DocumentId { get; set; }

    public string KeyId { get; set; } = string.Empty;

    public byte[] Nonce { get; set; } = [];

    public byte[] Ciphertext { get; set; } = [];

    public byte[] Tag { get; set; } = [];
}

/// <summary>A linha da tabela <c>outbox_messages</c>: o evento gravado junto do documento.</summary>
public sealed class OutboxMessageRow
{
    public Guid Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }
}
