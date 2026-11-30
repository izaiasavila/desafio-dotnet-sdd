using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Application.Summaries.GetSummary;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class GetSummaryHandlerTests
{
    private IDaySummaryQueries _queries = null!;
    private GetSummaryHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _queries = Substitute.For<IDaySummaryQueries>();
        _queries.ForDayAsync(Arg.Any<DateOnly>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                new SummaryLine("Cte", "PE", 1, 320.50m),
                new SummaryLine("Nfe", "PE", 2, 2300m),
            ]);
        _handler = new GetSummaryHandler(_queries);
    }

    [Test]
    [Property("Requisito", "004/FR-011")]
    public async Task Devolve_as_linhas_e_o_total_do_dia()
    {
        var result = await _handler.Handle(new GetSummaryQuery("2026-05-10", null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Date.Should().Be("2026-05-10");
        result.Value.TotalCount.Should().Be(3);
        result.Value.TotalAmount.Should().Be(2620.50m);
        result.Value.Items.Should().HaveCount(2);
        await _queries.Received(1).ForDayAsync(new DateOnly(2026, 5, 10), null, Arg.Any<CancellationToken>());
    }

    [Test]
    [Property("Requisito", "004/FR-011")]
    public async Task O_filtro_de_uf_chega_a_consulta()
    {
        await _handler.Handle(new GetSummaryQuery("2026-05-10", "SP"), CancellationToken.None);

        await _queries.Received(1).ForDayAsync(new DateOnly(2026, 5, 10), "SP", Arg.Any<CancellationToken>());
    }

    [Test]
    [Property("Requisito", "004/FR-011")]
    public async Task Dia_sem_linhas_tem_totais_zero()
    {
        _queries.ForDayAsync(Arg.Any<DateOnly>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns([]);

        var result = await _handler.Handle(new GetSummaryQuery("1990-01-01", null), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
        result.Value.TotalAmount.Should().Be(0m);
    }

    [TestCase(null, null, "date")]
    [TestCase("", null, "date")]
    [TestCase("10/05/2026", null, "date")]
    [TestCase("2026-02-30", null, "date")]
    [TestCase("2026-05-10T00:00:00", null, "date")]
    [TestCase("2026-05-10", "XX", "issuerUf")]
    [TestCase("2026-05-10", "EX", "issuerUf")]
    [TestCase("2026-05-10", "pe", "issuerUf")]
    [Property("Requisito", "004/FR-012")]
    public async Task Parametro_invalido_responde_validacao_por_parametro_sem_o_valor(string? date, string? uf, string parameter)
    {
        var result = await _handler.Handle(new GetSummaryQuery(date, uf), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("consulta.parametro_invalido");
        result.Error.Fields!.Keys.Should().ContainSingle().Which.Should().Be(parameter);
        var value = parameter == "date" ? date : uf;
        if (!string.IsNullOrEmpty(value) && value.Length > 2)
        {
            result.Error.Fields[parameter].Single().Should().NotContain(value);
        }

        await _queries.DidNotReceiveWithAnyArgs().ForDayAsync(default, default, default);
    }
}
