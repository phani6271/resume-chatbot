using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

const int MaxQuestionLength = 2000;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMemoryCache();           // Holds conversations while the app is running.
builder.Services.AddSingleton<ResumeChat>(); // One shared ResumeChat for the whole app.

// "ConnectionStrings:Default" comes from the CONNECTIONSTRINGS__DEFAULT environment variable.
// The factory makes a fresh, short-lived database link each time we need one.
var connectionString = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContextFactory<ChatDb>(options => options.UseSqlServer(connectionString,
    sql => sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null)));

// Limit how often each visitor can call us. Every question costs money, and a limit on
// /admin slows down password guessing. The counts are in memory, so a restart clears them.
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("chat", http => LimitPerVisitor(http, requests: 30, TimeSpan.FromMinutes(10)));
    options.AddPolicy("admin", http => LimitPerVisitor(http, requests: 10, TimeSpan.FromMinutes(1)));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancel) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Too many requests. Please wait a few minutes and try again.", cancel);
    };
});

// Behind a proxy (like Codespaces), the visitor's real address is in the X-Forwarded-For header.
// By default .NET only believes this header when the proxy is on this same machine.
builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedFor);

var app = builder.Build();

// Create the database and its table if they don't exist yet.
// If that fails, the chat still works; questions just aren't saved.
if (string.IsNullOrWhiteSpace(connectionString))
{
    app.Logger.LogWarning("CONNECTIONSTRINGS__DEFAULT is not set, so questions won't be saved. See README.md.");
}
else
{
    try
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await using var db = await app.Services.GetRequiredService<IDbContextFactory<ChatDb>>().CreateDbContextAsync();
        await db.Database.MigrateAsync(timeout.Token);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Could not set up the database. Fix the problem, then restart the app.");
    }
}

app.UseForwardedHeaders(); // Must come before the rate limiter, which needs the address.

// Serve wwwroot/index.html when someone opens the site.
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

// The page sends each question here.
app.MapPost("/api/chat", async (ChatRequest request, ResumeChat chat, HttpContext http) =>
{
    http.Response.ContentType = "text/plain; charset=utf-8";
    var question = request.Message?.Trim() ?? "";

    if (request.ConversationId == Guid.Empty || question.Length is 0 or > MaxQuestionLength)
    {
        http.Response.StatusCode = StatusCodes.Status400BadRequest;
        await http.Response.WriteAsync($"Please type a question of up to {MaxQuestionLength} characters.");
        return;
    }

    await chat.AskAsync(request.ConversationId, question, async text =>
    {
        await http.Response.WriteAsync(text, http.RequestAborted);
        await http.Response.Body.FlushAsync(http.RequestAborted); // Send this piece now, don't wait for more.
    }, http.RequestAborted);
}).RequireRateLimiting("chat");

// The owner's private list of saved questions.
app.MapGet("/admin", AdminPage.ShowAsync).RequireRateLimiting("admin");

app.Run();

// Gives each visitor (one IP address) their own counter, which starts again after each window.
static RateLimitPartition<string> LimitPerVisitor(HttpContext http, int requests, TimeSpan window) =>
    RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = requests, Window = window });

// The shape of the JSON the page sends us.
record ChatRequest(Guid ConversationId, string? Message);
