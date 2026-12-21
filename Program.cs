const int MaxQuestionLength = 2000;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMemoryCache();           // Holds conversations while the app is running.
builder.Services.AddSingleton<ResumeChat>(); // One shared ResumeChat for the whole app.

var app = builder.Build();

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

app.Run();

// The shape of the JSON the page sends us.
record ChatRequest(Guid ConversationId, string? Message);
