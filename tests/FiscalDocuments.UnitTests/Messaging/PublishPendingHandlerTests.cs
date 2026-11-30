using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Outbox.PublishPending;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class PublishPendingHandlerTests
{
    private sealed class FakeBatch(IReadOnlyList<PendingEvent> events) : IOutboxBatch
    {
        public IReadOnlyList<PendingEvent> Events { get; } = events;

        public List<Guid> Marked { get; } = [];

        public bool Committed { get; private set; }

        public Task MarkSentAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
        {
            Marked.AddRange(ids);
            return Task.CompletedTask;
        }

        public Task CommitAsync(CancellationToken cancellationToken)
        {
            Committed = true;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private static PendingEvent Pending() => new(Guid.CreateVersion7(), "DocumentReceived", "{}", DateTimeOffset.UtcNow);

    private static (PublishPendingHandler Handler, FakeBatch Batch, IEventPublisher Publisher) Build(params PendingEvent[] events)
    {
        var batch = new FakeBatch(events);
        var store = Substitute.For<IOutboxStore>();
        store.ClaimPendingAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(batch);
        var publisher = Substitute.For<IEventPublisher>();

        return (new PublishPendingHandler(store, publisher), batch, publisher);
    }

    [Test]
    [Property("Requisito", "004/FR-001")]
    [Property("Requisito", "004/FR-002")]
    public async Task Publica_cada_evento_do_lote_e_marca_todos_depois_da_confirmacao()
    {
        var events = new[] { Pending(), Pending(), Pending() };
        var (handler, batch, publisher) = Build(events);

        var result = await handler.Handle(new PublishPendingCommand(10), CancellationToken.None);

        result.Should().Be(new PublishPendingResult(3, Failed: false));
        await publisher.Received(3).PublishAsync(Arg.Any<PendingEvent>(), Arg.Any<CancellationToken>());
        batch.Marked.Should().Equal(events.Select(e => e.Id));
        batch.Committed.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "004/FR-002")]
    public async Task Falha_ou_falta_de_rota_para_o_lote_e_so_os_confirmados_antes_sao_marcados()
    {
        var events = new[] { Pending(), Pending(), Pending() };
        var (handler, batch, publisher) = Build(events);
        publisher.PublishAsync(events[1], Arg.Any<CancellationToken>())
            .Returns(_ => throw new PublishFailedException("sem rota"));

        var result = await handler.Handle(new PublishPendingCommand(10), CancellationToken.None);

        result.Should().Be(new PublishPendingResult(1, Failed: true));
        batch.Marked.Should().Equal(events[0].Id);
        batch.Committed.Should().BeTrue();
        await publisher.DidNotReceive().PublishAsync(events[2], Arg.Any<CancellationToken>());
    }

    [Test]
    [Property("Requisito", "004/FR-002")]
    public async Task Lote_vazio_nao_publica_nem_marca()
    {
        var (handler, batch, publisher) = Build();

        var result = await handler.Handle(new PublishPendingCommand(10), CancellationToken.None);

        result.Should().Be(new PublishPendingResult(0, Failed: false));
        batch.Marked.Should().BeEmpty();
        await publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default);
    }
}
