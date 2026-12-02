namespace Application.Users;

/// <summary>
/// Topes de la carga masiva. Salen de la sección `Bulk` de la configuración, así se ajustan sin
/// recompilar: cuerpo del pedido, cantidad de ítems y cargas simultáneas del endpoint.
/// </summary>
public sealed class BulkOptions
{
    public long MaxBodyBytes { get; set; } = 5_000_000;

    public int MaxItems { get; set; } = 1_000;

    public int MaxConcurrentRequests { get; set; } = 1;
}
