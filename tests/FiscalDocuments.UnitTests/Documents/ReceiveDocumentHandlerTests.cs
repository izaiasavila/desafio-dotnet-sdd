using System.Globalization;
using System.Security.Cryptography;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Documents.ReceiveDocument;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class ReceiveDocumentHandlerTests
{
    private IFiscalXmlReader _reader = null!;
    private IIdentityHasher _hasher = null!;
    private IXmlProtector _protector = null!;
    private IDocumentStore _store = null!;
    private ReceiveDocumentHandler _handler = null!;
    private readonly byte[] _content = [1, 2, 3, 4];
    private ParsedDocument _parsed = null!;

    [SetUp]
    public void Setup()
    {
        _reader = Substitute.For<IFiscalXmlReader>();
        _hasher = Substitute.For<IIdentityHasher>();
        _protector = Substitute.For<IXmlProtector>();
        _store = Substitute.For<IDocumentStore>();
        var sample = new NfeSample();
        AccessKey.TryCreate(DocumentType.Nfe, sample.Key, false, out var key);
        CpfCnpj.TryCreate(sample.Issuer, out var issuer);
        CpfCnpj.TryCreate(sample.Recipient, out var recipient);
        Uf.TryCreate("PE", false, out var uf);
        Money.TryCreate("1500.00", 13, out var total);
        _parsed = new ParsedDocument(key, "123", "1", DateTimeOffset.Parse("2026-05-10T14:30:00-03:00", CultureInfo.InvariantCulture), issuer, uf, recipient, total);

        _reader.Read(Arg.Any<byte[]>()).Returns(XmlReadResult.Success(_parsed));
        _hasher.HashAccessKey(Arg.Any<string>()).Returns(new byte[32]);
        _hasher.HashParty(Arg.Any<string>()).Returns(new byte[32]);
        _protector.Protect(Arg.Any<Guid>(), Arg.Any<byte[]>()).Returns(new ProtectedContent("k", new byte[12], [9], new byte[16]));
        _handler = new ReceiveDocumentHandler(_reader, _hasher, _protector, _store, TimeProvider.System);
    }

    private Task<Result<ReceiveDocumentResult>> Send() => _handler.Handle(new ReceiveDocumentCommand(_content), CancellationToken.None);

    [Test]
    [Property("Requisito", "002/FR-004")]
    public async Task Documento_novo_e_gravado_e_devolve_criado()
    {
        _store.FindAsync(default, default!, default).ReturnsForAnyArgs((ExistingDocument?)null);
        _store.TryAddAsync(default!, default).ReturnsForAnyArgs(AddOutcome.Added);

        var result = await Send();

        result.IsSuccess.Should().BeTrue();
        result.Value.Created.Should().BeTrue();
        result.Value.Type.Should().Be("Nfe");
        result.Value.AccessKey.Should().Be(_parsed.AccessKey.Display);
        await _store.Received(1).TryAddAsync(Arg.Is<NewDocument>(n => n.Document.Id == result.Value.Id), Arg.Any<CancellationToken>());
    }

    [Test]
    [Property("Requisito", "002/FR-005")]
    public async Task Mesmo_conteudo_devolve_o_mesmo_id_sem_gravar()
    {
        var id = Guid.CreateVersion7();
        _store.FindAsync(default, default!, default).ReturnsForAnyArgs(new ExistingDocument(id, DocumentType.Nfe, _parsed.AccessKey.Display, SHA256.HashData(_content)));

        var result = await Send();

        result.Value.Created.Should().BeFalse();
        result.Value.Id.Should().Be(id);
        await _store.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
    }

    [Test]
    [Property("Requisito", "002/FR-006")]
    public async Task Conteudo_diferente_para_a_mesma_chave_e_conflito_sem_gravar()
    {
        _store.FindAsync(default, default!, default).ReturnsForAnyArgs(new ExistingDocument(Guid.CreateVersion7(), DocumentType.Nfe, "x", SHA256.HashData([9, 9])));

        var result = await Send();

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("documento.conteudo_diferente");
        await _store.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
    }

    [Test]
    [Property("Requisito", "002/FR-007")]
    public async Task Disputa_perdida_procura_de_novo_e_decide_pelo_que_ganhou()
    {
        var winner = new ExistingDocument(Guid.CreateVersion7(), DocumentType.Nfe, "x", SHA256.HashData(_content));
        _store.FindAsync(default, default!, default).ReturnsForAnyArgs((ExistingDocument?)null, winner);
        _store.TryAddAsync(default!, default).ReturnsForAnyArgs(AddOutcome.Duplicate);

        var result = await Send();

        result.Value.Created.Should().BeFalse();
        result.Value.Id.Should().Be(winner.Id);
    }

    [Test]
    [Property("Requisito", "002/FR-007")]
    public async Task Disputa_perdida_para_conteudo_diferente_e_conflito()
    {
        var winner = new ExistingDocument(Guid.CreateVersion7(), DocumentType.Nfe, "x", SHA256.HashData([7]));
        _store.FindAsync(default, default!, default).ReturnsForAnyArgs((ExistingDocument?)null, winner);
        _store.TryAddAsync(default!, default).ReturnsForAnyArgs(AddOutcome.Duplicate);

        var result = await Send();

        result.Error!.Type.Should().Be(ErrorType.Conflict);
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    public async Task Erro_de_leitura_vira_unprocessable_com_o_codigo_e_nada_e_gravado()
    {
        _reader.Read(Arg.Any<byte[]>()).Returns(XmlReadResult.Failure("xml.campo_invalido", "Campo X fora do formato."));

        var result = await Send();

        result.Error!.Type.Should().Be(ErrorType.Unprocessable);
        result.Error.Code.Should().Be("xml.campo_invalido");
        result.Error.Message.Should().Be("Campo X fora do formato.");
        await _store.DidNotReceiveWithAnyArgs().FindAsync(default, default!, default);
        await _store.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public async Task O_documento_gravado_leva_hashes_e_o_conteudo_cifrado_com_o_id_do_documento()
    {
        _store.FindAsync(default, default!, default).ReturnsForAnyArgs((ExistingDocument?)null);
        _store.TryAddAsync(default!, default).ReturnsForAnyArgs(AddOutcome.Added);

        var result = await Send();

        _protector.Received(1).Protect(result.Value.Id, _content);
        _hasher.Received().HashAccessKey(_parsed.AccessKey.Value);
        _hasher.Received().HashParty(_parsed.Issuer.Value);
        await _store.Received(1).TryAddAsync(
            Arg.Is<NewDocument>(n => n.Document.ContentSha256.SequenceEqual(SHA256.HashData(_content)) && n.Content.KeyId == "k"),
            Arg.Any<CancellationToken>());
    }
}
