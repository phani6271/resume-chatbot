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

// Serve wwwroot/index.html when someone opens the site.
app.UseDefaultFiles();
app.UseStaticFiles();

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
});

// The owner's private list of saved questions.
app.MapGet("/admin", AdminPage.ShowAsync);

app.Run();

// The shape of the JSON the page sends us.
record ChatRequest(Guid ConversationId, string? Message);
