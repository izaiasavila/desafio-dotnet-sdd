using System.Security.Cryptography;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Documents.ReceiveDocument;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class ReceiveDeletedDocumentTests
{
    private static readonly byte[] Content = [1, 2, 3, 4];

    private static (ReceiveDocumentHandler Handler, IDocumentStore Store) Build(byte[] storedSha)
    {
        var sample = new NfeSample();
        AccessKey.TryCreate(DocumentType.Nfe, sample.Key, false, out var key);
        CpfCnpj.TryCreate(sample.Issuer, out var issuer);
        Uf.TryCreate("PE", false, out var uf);
        Money.TryCreate("1500.00", 13, out var total);
        var parsed = new ParsedDocument(key, "123", "1", DateTimeOffset.UtcNow, issuer, uf, null, total);
        var reader = Substitute.For<IFiscalXmlReader>();
        reader.Read(Arg.Any<byte[]>()).Returns(XmlReadResult.Success(parsed));
        var hasher = Substitute.For<IIdentityHasher>();
        hasher.HashAccessKey(Arg.Any<string>()).Returns(new byte[32]);
        hasher.HashParty(Arg.Any<string>()).Returns(new byte[32]);
        var store = Substitute.For<IDocumentStore>();
        store.FindAsync(default, default!, default).ReturnsForAnyArgs(
            new ExistingDocument(Guid.CreateVersion7(), DocumentType.Nfe, "x", storedSha, IsDeleted: true));

        return (new ReceiveDocumentHandler(reader, hasher, Substitute.For<IXmlProtector>(), store, TimeProvider.System), store);
    }

    [TestCase(true)]
    [TestCase(false)]
    [Property("Requisito", "003/FR-018")]
    public async Task Chave_de_documento_excluido_responde_409_com_o_mesmo_conteudo_ou_com_outro_sem_gravar(bool sameContent)
    {
        var (handler, store) = Build(sameContent ? SHA256.HashData(Content) : SHA256.HashData([9]));

        var result = await handler.Handle(new ReceiveDocumentCommand(Content), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("documento.excluido");
        await store.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
    }
}
