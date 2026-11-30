using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Documents.ReviewDocument;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class ReviewDocumentHandlerTests
{
    private readonly Guid _id = Guid.CreateVersion7();
    private IDocumentQueries _queries = null!;
    private IDocumentCommands _commands = null!;
    private IDocumentAuditLog _audit = null!;
    private ReviewDocumentHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _queries = Substitute.For<IDocumentQueries>();
        _commands = Substitute.For<IDocumentCommands>();
        _audit = Substitute.For<IDocumentAuditLog>();
        _handler = new ReviewDocumentHandler(_queries, _commands, _audit);
    }

    private DocumentDetail Detail(string status = "Received", bool deleted = false, string version = "10") => new(
        new DocumentSummary(_id, "Nfe", "chave", "1", "1", DateTimeOffset.UtcNow, "2026-05-10", "11222333000181", "PE", null, 10m, status, DateTimeOffset.UtcNow),
        null,
        deleted,
        version);

    private Task<Result<DocumentDetail>> Send(string? ifMatch, DocumentStatus status = DocumentStatus.Reviewed) =>
        _handler.Handle(new ReviewDocumentCommand(_id, status, ifMatch, "cliente"), CancellationToken.None);

    [Test]
    [Property("Requisito", "003/FR-013")]
    public async Task Sem_versao_responde_428_antes_de_qualquer_leitura()
    {
        var result = await Send(ifMatch: null);

        result.Error!.Type.Should().Be(ErrorType.PreconditionRequired);
        result.Error.Code.Should().Be("documento.versao_obrigatoria");
        await _queries.DidNotReceiveWithAnyArgs().FindAsync(default, default);
    }

    [Test]
    [Property("Requisito", "003/FR-013")]
    public async Task Inexistente_responde_404_e_excluido_responde_410_mesmo_com_versao_antiga()
    {
        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns((DocumentDetail?)null);
        (await Send("10")).Error!.Type.Should().Be(ErrorType.NotFound);

        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns(Detail(deleted: true, version: "99"));
        (await Send("10")).Error!.Type.Should().Be(ErrorType.Gone);
        await _commands.DidNotReceiveWithAnyArgs().ReviewAsync(default, default!, default);
    }

    [TestCase("9")]
    [TestCase("")]
    [Property("Requisito", "003/FR-013")]
    public async Task Versao_antiga_ou_mal_formada_responde_412_sem_gravar(string ifMatch)
    {
        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns(Detail());

        var result = await Send(ifMatch);

        result.Error!.Type.Should().Be(ErrorType.PreconditionFailed);
        result.Error.Code.Should().Be("documento.versao_desatualizada");
        await _commands.DidNotReceiveWithAnyArgs().ReviewAsync(default, default!, default);
    }

    [Test]
    [Property("Requisito", "003/FR-011")]
    public async Task A_versao_vem_antes_da_transicao_na_ordem_das_verificacoes()
    {
        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns(Detail(status: "Reviewed"));

        var result = await Send("9");

        result.Error!.Type.Should().Be(ErrorType.PreconditionFailed);
    }

    [TestCase("Reviewed", DocumentStatus.Reviewed)]
    [TestCase("Received", DocumentStatus.Received)]
    [TestCase("Reviewed", DocumentStatus.Received)]
    [Property("Requisito", "003/FR-011")]
    public async Task Transicao_que_nao_e_received_para_reviewed_responde_422(string current, DocumentStatus requested)
    {
        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns(Detail(status: current));

        var result = await Send("10", requested);

        result.Error!.Type.Should().Be(ErrorType.Unprocessable);
        result.Error.Code.Should().Be("documento.transicao_invalida");
        await _commands.DidNotReceiveWithAnyArgs().ReviewAsync(default, default!, default);
    }

    [Test]
    [Property("Requisito", "003/FR-013")]
    public async Task Conflito_na_gravacao_responde_412()
    {
        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns(Detail());
        _commands.ReviewAsync(_id, "10", Arg.Any<CancellationToken>()).Returns((ReviewOutcome.Stale, (DocumentDetail?)null));

        var result = await Send("10");

        result.Error!.Type.Should().Be(ErrorType.PreconditionFailed);
        _audit.DidNotReceiveWithAnyArgs().StatusReviewed(default, default);
    }

    [Test]
    [Property("Requisito", "003/FR-011")]
    public async Task Alteracao_valida_devolve_o_documento_novo_e_registra_o_acesso()
    {
        _queries.FindAsync(_id, Arg.Any<CancellationToken>()).Returns(Detail());
        _commands.ReviewAsync(_id, "10", Arg.Any<CancellationToken>()).Returns((ReviewOutcome.Applied, (DocumentDetail?)Detail(status: "Reviewed", version: "11")));

        var result = await Send("10");

        result.IsSuccess.Should().BeTrue();
        result.Value.Version.Should().Be("11");
        _audit.Received(1).StatusReviewed(_id, "cliente");
    }
}
