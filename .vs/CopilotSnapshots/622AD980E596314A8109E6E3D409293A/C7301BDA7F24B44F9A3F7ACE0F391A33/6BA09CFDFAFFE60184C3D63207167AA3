using System.Net;
using Mrp.Server.Http;        // Router
using Mrp.Server.Storage;     // InMemoryStore, IMrpRepository, PostgresRepository
using Semesterprojekt.Services; // AuthService

namespace Semesterprojekt;

internal class Program
{
    static async Task Main(string[] args)
    {
        // Choose storage implementation based on environment variable
        var conn = Environment.GetEnvironmentVariable("MRP_DB");
        IMrpRepository store = string.IsNullOrWhiteSpace(conn) ? new InMemoryStore() : new PostgresRepository(conn);

        var auth = new AuthService(store);
        var router = new Router(store, auth);

        // HTTP Listener
        var listener = new HttpListener();
        listener.Prefixes.Add("http://localhost:8080/");
        listener.Start();
        Console.WriteLine("MRP server listening on http://localhost:8080/");

        // Request loop
        while (true)
        {
            var ctx = await listener.GetContextAsync();
            _ = Task.Run(async () => await router.HandleAsync(ctx));
        }
    }
}
