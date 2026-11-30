using System.Security.Cryptography;

namespace FiscalDocuments.IntegrationTests.Infrastructure;

/// <summary>
/// Chaves de cifra e de busca dos testes, geradas a cada execução da suíte. Nunca vêm de
/// configuração, do repositório ou do <c>user-secrets</c>.
/// </summary>
public static class TestKeys
{
    public const string ActiveKeyId = "k-teste";

    public static byte[] CipherKey { get; } = RandomNumberGenerator.GetBytes(32);

    public static byte[] IndexKey { get; } = RandomNumberGenerator.GetBytes(32);
}
