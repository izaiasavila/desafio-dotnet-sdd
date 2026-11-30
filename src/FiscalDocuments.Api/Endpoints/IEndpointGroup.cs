namespace FiscalDocuments.Api.Endpoints;

/// <summary>
/// Um grupo de endpoints de um recurso. Cada recurso implementa esta interface e se
/// registra na injeção de dependência; o <c>Program</c> mapeia todos sob <c>/api</c>.
/// </summary>
public interface IEndpointGroup
{
    void Map(RouteGroupBuilder api);
}
