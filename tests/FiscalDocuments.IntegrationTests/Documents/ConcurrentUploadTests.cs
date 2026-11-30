using System.Net;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class ConcurrentUploadTests : DocumentsApiTestBase
{
    [Test]
    [Property("Requisito", "002/FR-007")]
    [Property("Requisito", "002/SC-002")]
    public async Task Dez_envios_simultaneos_do_mesmo_arquivo_deixam_um_documento_e_um_conteudo()
    {
        for (var repetition = 1; repetition <= 20; repetition++)
        {
            await ClearAsync();
            var xml = new NfeSample { Number = repetition.ToString(System.Globalization.CultureInfo.InvariantCulture) }.Build();

            var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => UploadAsync(xml))));

            responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created || r.StatusCode == HttpStatusCode.OK, $"repetição {repetition}");
            var ids = new HashSet<Guid>();
            foreach (var response in responses)
            {
                ids.Add((await JsonAsync(response)).GetProperty("id").GetGuid());
            }

            ids.Should().HaveCount(1, $"repetição {repetition}");
            responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1, $"repetição {repetition}");
            (await CountAsync("documents")).Should().Be(1, $"repetição {repetition}");
            (await CountAsync("document_contents")).Should().Be(1, $"repetição {repetition}");
        }
    }
}
