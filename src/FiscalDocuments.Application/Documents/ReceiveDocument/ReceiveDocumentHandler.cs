using System.Security.Cryptography;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using MediatR;

namespace FiscalDocuments.Application.Documents.ReceiveDocument;

public sealed class ReceiveDocumentHandler(
    IFiscalXmlReader reader,
    IIdentityHasher hasher,
    IXmlProtector protector,
    IDocumentStore store,
    TimeProvider clock) : IRequestHandler<ReceiveDocumentCommand, Result<ReceiveDocumentResult>>
{
    public async Task<Result<ReceiveDocumentResult>> Handle(ReceiveDocumentCommand command, CancellationToken cancellationToken)
    {
        var read = reader.Read(command.Content);

        if (read.Error is not null)
        {
            return Result.Failure<ReceiveDocumentResult>(new Error(ErrorType.Unprocessable, read.Error.Code, read.Error.Message));
        }

        var parsed = read.Document!;
        var contentSha256 = SHA256.HashData(command.Content);
        var accessKeyHash = hasher.HashAccessKey(parsed.AccessKey.Value);

        var existing = await store.FindAsync(parsed.Type, accessKeyHash, cancellationToken);

        if (existing is not null)
        {
            return Decide(existing, contentSha256);
        }

        var document = Document.Receive(
            Guid.CreateVersion7(),
            parsed.AccessKey,
            accessKeyHash,
            parsed.Number,
            parsed.Series,
            parsed.IssuedAt,
            parsed.Issuer,
            hasher.HashParty(parsed.Issuer.Value),
            parsed.IssuerUf,
            parsed.Recipient,
            parsed.Recipient is { } recipient ? hasher.HashParty(recipient.Value) : null,
            parsed.TotalAmount,
            contentSha256,
            clock.GetUtcNow());

        var content = protector.Protect(document.Id, command.Content);
        var outcome = await store.TryAddAsync(new NewDocument(document, content, DocumentReceivedEvent.From(document)), cancellationToken);

        if (outcome == AddOutcome.Added)
        {
            return Result.Success(new ReceiveDocumentResult(document.Id, document.Type.ToString(), document.AccessKey.Display, Created: true));
        }

        // Outro envio da mesma chave gravou primeiro: procura de novo e decide pelo que ganhou.
        var winner = await store.FindAsync(parsed.Type, accessKeyHash, cancellationToken)
            ?? throw new InvalidOperationException("O armazenamento recusou por duplicidade, mas o documento não foi encontrado.");

        return Decide(winner, contentSha256);
    }

    private static Result<ReceiveDocumentResult> Decide(ExistingDocument existing, byte[] contentSha256) =>
        existing.IsDeleted
            ? Result.Failure<ReceiveDocumentResult>(new Error(
                ErrorType.Conflict,
                "documento.excluido",
                "Já existiu um documento com esta chave e ele foi excluído. O reenvio não o restaura."))
            : existing.ContentSha256.AsSpan().SequenceEqual(contentSha256)
            ? Result.Success(new ReceiveDocumentResult(existing.Id, existing.Type.ToString(), existing.AccessKeyDisplay, Created: false))
            : Result.Failure<ReceiveDocumentResult>(new Error(
                ErrorType.Conflict,
                "documento.conteudo_diferente",
                "Já existe um documento com esta chave e conteúdo diferente."));
}
