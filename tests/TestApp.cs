using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Runs the real app in memory, with safe settings. Each test makes its own, so tests can't affect each other.
public class TestApp(string adminPassword = TestApp.AdminPassword) : WebApplicationFactory<Program>
{
    public const string AdminPassword = "correct-password";

    public TestDatabase Database { get; } = new();

    // Runs once, before any test. It replaces the real API key and sends any request meant
    // for Claude to an address where nothing is listening, so tests can never cost money.
    [ModuleInitializer]
    internal static void BlockRealApi()
    {
        Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "fake-key-for-tests");
        Environment.SetEnvironmentVariable("ANTHROPIC_BASE_URL", "http://127.0.0.1:1");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", ""); // Never connect to the real SQL Server.
        builder.UseSetting("ADMIN_PASSWORD", adminPassword);
        builder.ConfigureTestServices(services => services.AddSingleton<IDbContextFactory<ChatDb>>(Database));
    }

    // Sends a question the same way the page does.
    public Task<HttpResponseMessage> AskAsync(Guid conversationId, string? message) =>
        CreateClient().PostAsJsonAsync("/api/chat", new { conversationId, message });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) Database.Dispose();
    }
}

// A small temporary database (SQLite) that lives in memory and disappears after the test.
public class TestDatabase : IDbContextFactory<ChatDb>, IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public TestDatabase(bool createTables = true)
    {
        connection.Open(); // The database exists only while this connection is open.
        if (!createTables) return;
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }

    public ChatDb CreateDbContext() =>
        new(new DbContextOptionsBuilder<ChatDb>().UseSqlite(connection).Options);

    public void Dispose() => connection.Dispose();
}
