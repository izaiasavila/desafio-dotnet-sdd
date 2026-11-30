using System.Globalization;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>Seção <c>Messaging</c>: o prefixo dos nomes no broker e o limite de entregas da fila do resumo.</summary>
public sealed class MessagingSettings
{
    public const string Section = "Messaging";

    public string? Prefix { get; set; }

    public int? DeliveryLimit { get; set; } = 20;
}

/// <summary>Seção <c>Worker</c>: saúde, outbox e consumidor (contracts/configuracao.md).</summary>
public sealed class WorkerSettings
{
    public const string Section = "Worker";

    public HealthSettings Health { get; set; } = new();

    public OutboxSettings Outbox { get; set; } = new();

    public ConsumerSettings Consumer { get; set; } = new();

    public sealed class HealthSettings
    {
        public int? Port { get; set; } = 5090;
    }

    public sealed class OutboxSettings
    {
        public int? BatchSize { get; set; } = 100;

        public int? PollIntervalMilliseconds { get; set; } = 2000;

        public int? RetentionDays { get; set; } = 7;
    }

    public sealed class ConsumerSettings
    {
        public int? Prefetch { get; set; } = 10;

        public string? RetryDelaysMilliseconds { get; set; } = "10000,60000,300000";

        /// <summary>As esperas lidas da lista, ou <c>null</c> se algum item não for um inteiro.</summary>
        public IReadOnlyList<int>? ParsedRetryDelays()
        {
            if (string.IsNullOrWhiteSpace(RetryDelaysMilliseconds))
            {
                return null;
            }

            var delays = new List<int>();

            foreach (var item in RetryDelaysMilliseconds.Split(',', StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(item, NumberStyles.None, CultureInfo.InvariantCulture, out var delay))
                {
                    return null;
                }

                delays.Add(delay);
            }

            return delays;
        }
    }
}
