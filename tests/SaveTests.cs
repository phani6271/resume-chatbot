using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

// Checks that questions and answers are saved in the database.
public class SaveTests
{
    private readonly SavedQuestion example = new()
    {
        ConversationId = Guid.NewGuid(),
        Question = "What are their skills?",
        Answer = "C# and Angular.",
        AskedAtUtc = new DateTime(2026, 1, 2, 3, 4, 5),
    };

    // Everything we save can be read back unchanged.
    [Fact]
    public async Task Question_and_answer_are_saved()
    {
        using var database = new TestDatabase();

        await MakeChat(database).SaveToDatabaseAsync(example);

        using var db = database.CreateDbContext();
        var saved = Assert.Single(db.SavedQuestions);
        Assert.Equal(example.ConversationId, saved.ConversationId);
        Assert.Equal(example.Question, saved.Question);
        Assert.Equal(example.Answer, saved.Answer);
        Assert.Equal(example.AskedAtUtc, saved.AskedAtUtc);
    }

    // This database has no tables, so saving fails. The test passes if no error reaches the visitor's chat.
    [Fact]
    public async Task Broken_database_does_not_crash_the_chat()
    {
        using var database = new TestDatabase(createTables: false);

        var error = await Record.ExceptionAsync(() => MakeChat(database).SaveToDatabaseAsync(example));

        Assert.Null(error);
    }

    // Builds the chat with the temporary database. It only checks that a connection string exists; it isn't used.
    private static ResumeChat MakeChat(TestDatabase database)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = "not used" })
            .Build();
        return new ResumeChat(
            new MemoryCache(new MemoryCacheOptions()),
            env: null!, // Only needed to find resume.md, which saving doesn't use.
            config, database, NullLogger<ResumeChat>.Instance);
    }
}
