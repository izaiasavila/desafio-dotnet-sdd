using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Summaries.AddToSummary;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class AddToSummaryHandlerTests
{
    private static readonly DocumentReceivedEvent Received = new(Guid.CreateVersion7(), "Nfe", "2026-05-10", "PE", 1500m);

    [TestCase(SummaryOutcome.Added)]
    [TestCase(SummaryOutcome.AlreadySummed)]
    [Property("Requisito", "004/FR-006")]
    [Property("Requisito", "004/FR-008")]
    public async Task Devolve_o_que_o_armazenamento_decidiu(SummaryOutcome outcome)
    {
        var store = Substitute.For<ISummaryStore>();
        store.AddAsync(Received, Arg.Any<CancellationToken>()).Returns(outcome);

        var result = await new AddToSummaryHandler(store).Handle(new AddToSummaryCommand(Received), CancellationToken.None);

        result.Should().Be(outcome);
        await store.Received(1).AddAsync(Received, Arg.Any<CancellationToken>());
    }

    [Test]
    [Property("Requisito", "004/FR-007")]
    public async Task Falha_do_armazenamento_chega_ao_chamador_para_a_mensagem_nao_ser_confirmada()
    {
        var store = Substitute.For<ISummaryStore>();
        store.AddAsync(Received, Arg.Any<CancellationToken>()).Returns<SummaryOutcome>(_ => throw new InvalidOperationException("banco fora"));

        var act = () => new AddToSummaryHandler(store).Handle(new AddToSummaryCommand(Received), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
