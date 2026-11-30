using System.Security.Cryptography;
using FiscalDocuments.Application.Documents.GetDocumentXml;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class GetDocumentXmlHandlerTests
{
    private static readonly byte[] Xml = [1, 2, 3, 4, 5];
    private readonly Guid _id = Guid.CreateVersion7();
    private IDocumentQueries _queries = null!;
    private IXmlProtector _protector = null!;
    private IDocumentAuditLog _audit = null!;
    private GetDocumentXmlHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _queries = Substitute.For<IDocumentQueries>();
        _protector = Substitute.For<IXmlProtector>();
        _audit = Substitute.For<IDocumentAuditLog>();
        _handler = new GetDocumentXmlHandler(_queries, _protector, _audit);
    }

    private void Stored(bool deleted) =>
        _queries.FindContentAsync(_id, Arg.Any<CancellationToken>())
            .Returns(new StoredContent(_id, deleted, new ProtectedContent("k-antiga", new byte[12], [9, 9], new byte[16])));

    [Test]
    [Property("Requisito", "003/FR-009")]
    public async Task Decifra_com_o_identificador_do_documento_e_devolve_os_bytes_originais()
    {
        Stored(deleted: false);
        _protector.Unprotect(_id, Arg.Any<ProtectedContent>()).Returns(Xml);

        var result = await _handler.Handle(new GetDocumentXmlQuery(_id, "cliente"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(Xml);
    }

    [Test]
    [Property("Requisito", "003/FR-027")]
    public async Task Download_bem_sucedido_registra_o_acesso_com_o_sub_e_falha_nao_registra_acesso()
    {
        Stored(deleted: false);
        _protector.Unprotect(_id, Arg.Any<ProtectedContent>()).Returns(Xml);

        await _handler.Handle(new GetDocumentXmlQuery(_id, "cliente-x"), CancellationToken.None);

        _audit.Received(1).XmlDownloaded(_id, "cliente-x");

        _protector.Unprotect(_id, Arg.Any<ProtectedContent>()).Returns<byte[]>(_ => throw new InvalidOperationException("falta a chave"));
        _audit.ClearReceivedCalls();

        var act = () => _handler.Handle(new GetDocumentXmlQuery(_id, "cliente-x"), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _audit.DidNotReceiveWithAnyArgs().XmlDownloaded(default, default);
    }

    [Test]
    [Property("Requisito", "003/FR-009")]
    public async Task Excluido_responde_gone_sem_decifrar()
    {
        Stored(deleted: true);

        var result = await _handler.Handle(new GetDocumentXmlQuery(_id, "cliente"), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Gone);
        _protector.DidNotReceiveWithAnyArgs().Unprotect(default, default!);
    }

    [Test]
    [Property("Requisito", "003/FR-009")]
    public async Task Inexistente_responde_nao_encontrado_sem_decifrar()
    {
        _queries.FindContentAsync(_id, Arg.Any<CancellationToken>()).Returns((StoredContent?)null);

        var result = await _handler.Handle(new GetDocumentXmlQuery(_id, "cliente"), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        _protector.DidNotReceiveWithAnyArgs().Unprotect(default, default!);
    }

    [Test]
    [Property("Requisito", "003/FR-010")]
    public async Task Chave_fora_da_configuracao_registra_so_o_documento_e_a_chave_e_repete_a_excecao()
    {
        Stored(deleted: false);
        _protector.Unprotect(_id, Arg.Any<ProtectedContent>()).Returns<byte[]>(_ => throw new InvalidOperationException("A chave de cifra 'k-antiga' não está na configuração."));

        var act = () => _handler.Handle(new GetDocumentXmlQuery(_id, "cliente"), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _audit.Received(1).DecryptFailed(_id, "k-antiga");
    }

    [Test]
    [Property("Requisito", "003/FR-010")]
    public async Task Etiqueta_que_nao_confere_registra_o_documento_sem_o_conteudo_e_repete_a_excecao()
    {
        Stored(deleted: false);
        _protector.Unprotect(_id, Arg.Any<ProtectedContent>()).Returns<byte[]>(_ => throw new CryptographicException("falha"));

        var act = () => _handler.Handle(new GetDocumentXmlQuery(_id, "cliente"), CancellationToken.None);

        await act.Should().ThrowAsync<CryptographicException>();
        _audit.Received(1).DecryptFailed(_id, "k-antiga");
    }
}
