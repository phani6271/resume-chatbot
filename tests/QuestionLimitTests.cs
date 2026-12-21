using Anthropic.Models.Messages;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

// Checks that one chat can have 30 questions and no more.
public class QuestionLimitTests
{
    // After 30 answered questions, the next one is turned away.
    [Fact]
    public async Task Question_31_is_refused()
    {
        var reply = await AskAfterAsync(answeredQuestions: 30);

        Assert.Contains("reached its question limit", reply);
    }

    // After 29, one more is allowed. It gets past the limit, then fails because Claude is blocked in tests.
    [Fact]
    public async Task Question_30_is_allowed()
    {
        var reply = await AskAfterAsync(answeredQuestions: 29);

        Assert.Contains("something went wrong", reply);
    }

    // Puts a ready-made chat into the app's memory, then asks one more question in it.
    private static async Task<string> AskAfterAsync(int answeredQuestions)
    {
        using var app = new TestApp();
        var conversation = new Conversation("Test instructions");
        for (var i = 0; i < answeredQuestions; i++)
        {
            conversation.Messages.Add(new UserMessageParam { Content = "Question" });
            conversation.Messages.Add(new AssistantMessageParam { Content = "Answer" });
        }
        var id = Guid.NewGuid();
        app.Services.GetRequiredService<IMemoryCache>().Set(id, conversation);

        var response = await app.AskAsync(id, "One more question");
        return await response.Content.ReadAsStringAsync();
    }
}
