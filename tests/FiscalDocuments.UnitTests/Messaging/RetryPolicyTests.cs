using FiscalDocuments.Application.Events;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class RetryPolicyTests
{
    private static readonly int[] Defaults = [10_000, 60_000, 300_000];

    [Test]
    [Property("Requisito", "004/FR-013")]
    public void Com_as_tres_esperas_padrao_cada_falha_vai_para_a_espera_seguinte_e_a_quarta_para_o_erro()
    {
        var policy = new RetryPolicy(Defaults);

        policy.Decide(previousFailures: 0).Should().Be(new RetryDecision(RetryDestination.Wait, 1, 10_000));
        policy.Decide(1).Should().Be(new RetryDecision(RetryDestination.Wait, 2, 60_000));
        policy.Decide(2).Should().Be(new RetryDecision(RetryDestination.Wait, 3, 300_000));
        policy.Decide(3).Should().Be(new RetryDecision(RetryDestination.Error, 4, null));
    }

    [Test]
    [Property("Requisito", "004/FR-013")]
    public void O_evento_e_tentado_quatro_vezes_com_as_esperas_padrao()
    {
        new RetryPolicy(Defaults).MaxAttempts.Should().Be(4);
    }

    [Test]
    [Property("Requisito", "004/FR-013")]
    public void Esperas_configuradas_diferentes_mudam_o_caminho_e_o_total()
    {
        var policy = new RetryPolicy([100, 200]);

        policy.MaxAttempts.Should().Be(3);
        policy.Decide(1).Should().Be(new RetryDecision(RetryDestination.Wait, 2, 200));
        policy.Decide(2).Should().Be(new RetryDecision(RetryDestination.Error, 3, null));
    }

    [Test]
    [Property("Requisito", "004/FR-014")]
    public void Contador_alem_do_esperado_continua_indo_para_o_erro()
    {
        new RetryPolicy(Defaults).Decide(50).Destination.Should().Be(RetryDestination.Error);
    }

    [Test]
    [Property("Requisito", "004/FR-013")]
    public void O_nome_da_fila_de_espera_leva_o_tempo_em_milissegundos()
    {
        RetryPolicy.WaitQueueName("documents", 10_000).Should().Be("documents.summary.wait.10000");
        RetryPolicy.WaitQueueName("t1", 300).Should().Be("t1.summary.wait.300");
    }

    [Test]
    [Property("Requisito", "004/FR-013")]
    public void Sem_esperas_a_politica_e_recusada()
    {
        var create = () => new RetryPolicy([]);

        create.Should().Throw<ArgumentException>();
    }
}
