using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class DocumentStatusTransitionTests
{
    [Test]
    [Property("Requisito", "003/FR-011")]
    public void Received_para_Reviewed_e_a_unica_transicao_aceita()
    {
        DocumentStatusTransition.IsAllowed(DocumentStatus.Received, DocumentStatus.Reviewed).Should().BeTrue();
    }

    [TestCase(DocumentStatus.Reviewed, DocumentStatus.Reviewed)]
    [TestCase(DocumentStatus.Reviewed, DocumentStatus.Received)]
    [TestCase(DocumentStatus.Received, DocumentStatus.Received)]
    [Property("Requisito", "003/FR-011")]
    public void Qualquer_outra_transicao_e_recusada(DocumentStatus from, DocumentStatus to)
    {
        DocumentStatusTransition.IsAllowed(from, to).Should().BeFalse();
    }
}
