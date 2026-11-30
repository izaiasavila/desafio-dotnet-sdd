using FiscalDocuments.Application.Documents.DeleteDocument;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class DeleteDocumentHandlerTests
{
    private readonly Guid _id = Guid.CreateVersion7();
    private IDocumentCommands _commands = null!;
    private IDocumentAuditLog _audit = null!;
    private DeleteDocumentHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _commands = Substitute.For<IDocumentCommands>();
        _audit = Substitute.For<IDocumentAuditLog>();
        _handler = new DeleteDocumentHandler(_commands, _audit);
    }

    private Task<Result> Send(string? ifMatch = null) => _handler.Handle(new DeleteDocumentCommand(_id, ifMatch, "cliente"), CancellationToken.None);

    [Test]
    [Property("Requisito", "003/FR-015")]
    public async Task Exclusao_nova_tem_sucesso_e_registra_o_acesso()
    {
        _commands.DeleteAsync(_id, null, Arg.Any<CancellationToken>()).Returns(DeleteOutcome.Deleted);

        var result = await Send();

        result.IsSuccess.Should().BeTrue();
        _audit.Received(1).Deleted(_id, "cliente");
    }

    [Test]
    [Property("Requisito", "003/FR-015")]
    public async Task Ja_excluido_tem_sucesso_sem_registrar_de_novo()
    {
        _commands.DeleteAsync(_id, null, Arg.Any<CancellationToken>()).Returns(DeleteOutcome.AlreadyDeleted);

        var result = await Send();

        result.IsSuccess.Should().BeTrue();
        _audit.DidNotReceiveWithAnyArgs().Deleted(default, default);
    }

    [Test]
    [Property("Requisito", "003/FR-015")]
    public async Task Inexistente_responde_404()
    {
        _commands.DeleteAsync(_id, null, Arg.Any<CancellationToken>()).Returns(DeleteOutcome.NotFound);

        var result = await Send();

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("documento.nao_encontrado");
    }

    [TestCase("10")]
    [TestCase("")]
    [Property("Requisito", "003/FR-016")]
    public async Task Versao_informada_que_nao_e_a_atual_responde_412(string ifMatch)
    {
        _commands.DeleteAsync(_id, ifMatch, Arg.Any<CancellationToken>()).Returns(DeleteOutcome.Stale);

        var result = await Send(ifMatch);

        result.Error!.Type.Should().Be(ErrorType.PreconditionFailed);
        result.Error.Code.Should().Be("documento.versao_desatualizada");
        _audit.DidNotReceiveWithAnyArgs().Deleted(default, default);
    }

    [Test]
    [Property("Requisito", "003/FR-016")]
    public async Task Sem_versao_a_exclusao_vale_para_o_documento_como_estiver()
    {
        _commands.DeleteAsync(_id, null, Arg.Any<CancellationToken>()).Returns(DeleteOutcome.Deleted);

        await Send(ifMatch: null);

        await _commands.Received(1).DeleteAsync(_id, null, Arg.Any<CancellationToken>());
    }
}
