using FiscalDocuments.Infrastructure.Messaging;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class WorkerSettingsValidatorTests
{
    private static string? Failure(WorkerSettings settings)
    {
        var result = new WorkerSettingsValidator().Validate(null, settings);

        return result.Failed ? result.FailureMessage : null;
    }

    private static string? Failure(MessagingSettings settings)
    {
        var result = new MessagingSettingsValidator().Validate(null, settings);

        return result.Failed ? result.FailureMessage : null;
    }

    private static string? Failure(BrokerSettings settings)
    {
        var result = new BrokerSettingsValidator().Validate(null, settings);

        return result.Failed ? result.FailureMessage : null;
    }

    [Test]
    [Property("Requisito", "004/FR-023")]
    public void Os_padroes_sao_validos()
    {
        Failure(new WorkerSettings()).Should().BeNull();
        Failure(new MessagingSettings { Prefix = "documents" }).Should().BeNull();
        Failure(new BrokerSettings { ConnectionString = "amqp://guest:guest@localhost:5672/" }).Should().BeNull();
    }

    [Test]
    [Property("Requisito", "004/FR-023")]
    public void A_falta_do_broker_nao_e_configuracao_invalida()
    {
        Failure(new BrokerSettings { ConnectionString = "amqp://u:p@host-que-nao-existe.invalid:5999/" }).Should().BeNull();
        Failure(new BrokerSettings { ConnectionString = "amqps://u:p@broker.exemplo/vhost" }).Should().BeNull();
    }

    [TestCase(null, "ausente")]
    [TestCase("", "ausente")]
    [TestCase("http://u:segredo-da-uri@host/", "deve ser uma URI amqp ou amqps")]
    [TestCase("isto não é uma uri segredo-da-uri", "deve ser uma URI amqp ou amqps")]
    [Property("Requisito", "004/FR-023")]
    public void Uri_do_broker_invalida_cita_a_chave_e_a_regra_sem_o_valor(string? uri, string rule)
    {
        var message = Failure(new BrokerSettings { ConnectionString = uri });

        message.Should().Be($"Configuração inválida: ConnectionStrings:RabbitMq: {rule}");
        message.Should().NotContain("segredo-da-uri");
    }

    [TestCase(null, "Messaging:Prefix")]
    [TestCase("", "Messaging:Prefix")]
    [TestCase("Maiusculo", "Messaging:Prefix")]
    [TestCase("com espaço", "Messaging:Prefix")]
    [Property("Requisito", "004/FR-023")]
    public void Prefixo_invalido(string? prefix, string key)
    {
        Failure(new MessagingSettings { Prefix = prefix }).Should().StartWith($"Configuração inválida: {key}:");
    }

    [Test]
    [Property("Requisito", "004/FR-023")]
    public void Prefixo_com_mais_de_40_caracteres_e_invalido()
    {
        Failure(new MessagingSettings { Prefix = new string('a', 41) }).Should().StartWith("Configuração inválida: Messaging:Prefix:");
    }

    [TestCase(1)]
    [TestCase(1001)]
    [TestCase(null)]
    [Property("Requisito", "004/FR-023")]
    public void Limite_de_entregas_fora_de_2_a_1000(int? limit)
    {
        Failure(new MessagingSettings { Prefix = "documents", DeliveryLimit = limit }).Should().StartWith("Configuração inválida: Messaging:DeliveryLimit:");
    }

    [Test]
    [Property("Requisito", "004/FR-023")]
    public void Cada_numero_do_worker_fora_da_regra_cita_a_sua_chave()
    {
        Failure(new WorkerSettings { Health = new() { Port = 0 } }).Should().StartWith("Configuração inválida: Worker:Health:Port:");
        Failure(new WorkerSettings { Health = new() { Port = 70000 } }).Should().StartWith("Configuração inválida: Worker:Health:Port:");
        Failure(new WorkerSettings { Outbox = new() { BatchSize = 0 } }).Should().StartWith("Configuração inválida: Worker:Outbox:BatchSize:");
        Failure(new WorkerSettings { Outbox = new() { BatchSize = 1001 } }).Should().StartWith("Configuração inválida: Worker:Outbox:BatchSize:");
        Failure(new WorkerSettings { Outbox = new() { PollIntervalMilliseconds = 99 } }).Should().StartWith("Configuração inválida: Worker:Outbox:PollIntervalMilliseconds:");
        Failure(new WorkerSettings { Outbox = new() { RetentionDays = 0 } }).Should().StartWith("Configuração inválida: Worker:Outbox:RetentionDays:");
        Failure(new WorkerSettings { Outbox = new() { RetentionDays = 3651 } }).Should().StartWith("Configuração inválida: Worker:Outbox:RetentionDays:");
        Failure(new WorkerSettings { Consumer = new() { Prefetch = 0 } }).Should().StartWith("Configuração inválida: Worker:Consumer:Prefetch:");
    }

    [TestCase("")]
    [TestCase("abc")]
    [TestCase("300,200")]
    [TestCase("300,300")]
    [TestCase("50")]
    [TestCase("1,2,3,4,5,6,7,8,9,10,11")]
    [TestCase("100,86400001")]
    [Property("Requisito", "004/FR-023")]
    public void Lista_de_esperas_precisa_ser_crescente_de_1_a_10_valores_entre_100_e_86400000(string delays)
    {
        var message = Failure(new WorkerSettings { Consumer = new() { RetryDelaysMilliseconds = delays } });

        message.Should().Be("Configuração inválida: Worker:Consumer:RetryDelaysMilliseconds: deve ser uma lista crescente de 1 a 10 valores entre 100 e 86400000");
    }

    [TestCase("100")]
    [TestCase("10000,60000,300000")]
    [TestCase("100,200,300,400,500,600,700,800,900,1000")]
    [Property("Requisito", "004/FR-023")]
    public void Listas_de_esperas_validas(string delays)
    {
        Failure(new WorkerSettings { Consumer = new() { RetryDelaysMilliseconds = delays } }).Should().BeNull();
    }
}
