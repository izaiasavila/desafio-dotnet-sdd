using FiscalDocuments.Application.Documents.GetDocument;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class GetDocumentHandlerTests
{
    private static DocumentDetail Detail(Guid id, bool deleted) => new(
        new DocumentSummary(id, "Nfe", "chave", "1", "1", DateTimeOffset.UtcNow, "2026-05-10", "11222333000181", "PE", null, 10m, "Received", DateTimeOffset.UtcNow),
        null,
        deleted,
        "42");

    [Test]
    [Property("Requisito", "003/FR-008")]
    public async Task Documento_existente_devolve_o_detalhe()
    {
        var id = Guid.CreateVersion7();
        var queries = Substitute.For<IDocumentQueries>();
        queries.FindAsync(id, Arg.Any<CancellationToken>()).Returns(Detail(id, deleted: false));

        var result = await new GetDocumentHandler(queries).Handle(new GetDocumentQuery(id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Version.Should().Be("42");
    }

    [Test]
    [Property("Requisito", "003/FR-008")]
    public async Task Documento_inexistente_responde_nao_encontrado()
    {
        var queries = Substitute.For<IDocumentQueries>();
        queries.FindAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((DocumentDetail?)null);

        var result = await new GetDocumentHandler(queries).Handle(new GetDocumentQuery(Guid.NewGuid()), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("documento.nao_encontrado");
    }

    [Test]
    [Property("Requisito", "003/FR-008")]
    public async Task Documento_excluido_responde_gone()
    {
        var id = Guid.CreateVersion7();
        var queries = Substitute.For<IDocumentQueries>();
        queries.FindAsync(id, Arg.Any<CancellationToken>()).Returns(Detail(id, deleted: true));

        var result = await new GetDocumentHandler(queries).Handle(new GetDocumentQuery(id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Gone);
        result.Error.Code.Should().Be("documento.excluido");
    }
}
