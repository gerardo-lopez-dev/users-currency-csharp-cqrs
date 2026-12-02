namespace Api.Tests;

/// <summary>
/// Base de los tests de integración: una fábrica (y una base temporal) por instancia, y un cliente
/// con la clave de prueba.
/// </summary>
public abstract class IntegrationTest : IDisposable
{
    protected const string ApiKey = "dev-only-change-me";

    protected ApiFactory Factory { get; } = new();

    protected HttpClient Client { get; }

    protected IntegrationTest()
    {
        Client = Factory.CreateClient();
        Client.DefaultRequestHeaders.Add("X-API-KEY", ApiKey);
    }

    public void Dispose() => Factory.Dispose();
}
