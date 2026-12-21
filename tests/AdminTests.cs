using System.Net;
using System.Net.Http.Headers;
using System.Text;

// Checks that only the owner can open /admin.
public class AdminTests
{
    // Without signing in, the page stays closed and the browser is told to ask for a password.
    [Fact]
    public async Task No_sign_in_is_refused()
    {
        using var app = new TestApp();

        var response = await app.CreateClient().GetAsync("/admin");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Basic", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
    }

    // A wrong password doesn't open the page.
    [Fact]
    public async Task Wrong_password_is_refused()
    {
        using var app = new TestApp();

        var response = await OpenAdminAsync(app, "admin", "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The right password opens the page, whatever the username is.
    [Theory]
    [InlineData("admin")]
    [InlineData("anything")]
    [InlineData("")]
    public async Task Right_password_opens_the_page(string username)
    {
        using var app = new TestApp();

        var response = await OpenAdminAsync(app, username, TestApp.AdminPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Saved questions", await response.Content.ReadAsStringAsync());
    }

    // If the owner never set a password, an empty one must not work.
    [Fact]
    public async Task Page_stays_locked_when_no_password_is_set_up()
    {
        using var app = new TestApp(adminPassword: "");

        var response = await OpenAdminAsync(app, "admin", "");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Code typed by a visitor is shown as plain text, so it can't run in the owner's browser.
    [Fact]
    public async Task Visitors_html_is_shown_as_text()
    {
        using var app = new TestApp();
        using (var db = app.Database.CreateDbContext())
        {
            db.SavedQuestions.Add(new SavedQuestion { Question = "<script>bad()</script>", Answer = "<b>hi</b>" });
            await db.SaveChangesAsync();
        }

        var response = await OpenAdminAsync(app, "admin", TestApp.AdminPassword);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("&lt;script&gt;bad()&lt;/script&gt;", html);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<b>", html);
    }

    // Opens /admin the way a browser does after you fill in its password box.
    private static Task<HttpResponseMessage> OpenAdminAsync(TestApp app, string username, string password)
    {
        var client = app.CreateClient();
        var signIn = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", signIn);
        return client.GetAsync("/admin");
    }
}
