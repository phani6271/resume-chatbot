using System.Net;

// Checks which questions the app accepts before it asks Claude.
public class InputTests
{
    // An empty question is refused, and so is one with only spaces or with no message at all.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Empty_message_is_refused(string? message)
    {
        using var app = new TestApp();

        var response = await app.AskAsync(Guid.NewGuid(), message);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Please type a question", await response.Content.ReadAsStringAsync());
    }

    // 2,001 characters is one too many.
    [Fact]
    public async Task Too_long_message_is_refused()
    {
        using var app = new TestApp();

        var response = await app.AskAsync(Guid.NewGuid(), new string('a', 2001));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("up to 2000 characters", await response.Content.ReadAsStringAsync());
    }

    // Exactly 2,000 characters is still allowed.
    [Fact]
    public async Task Longest_allowed_message_is_accepted()
    {
        using var app = new TestApp();

        var response = await app.AskAsync(Guid.NewGuid(), new string('a', 2000));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Without a real conversation ID, the app can't tell which chat the question belongs to.
    [Fact]
    public async Task Missing_conversation_id_is_refused()
    {
        using var app = new TestApp();

        var response = await app.AskAsync(Guid.Empty, "What are their skills?");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
