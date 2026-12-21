using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

// The private /admin page, which lists the saved questions.
public static class AdminPage
{
    private const int MaxRows = 200;

    public static async Task<IResult> ShowAsync(
        HttpContext http, IConfiguration config, IDbContextFactory<ChatDb> dbFactory, ILogger<ChatDb> logger)
    {
        http.Response.Headers.CacheControl = "no-store"; // Don't let the browser keep a copy.

        if (!IsOwner(http.Request, config["ADMIN_PASSWORD"]))
        {
            // This header makes the browser show its own password box.
            http.Response.Headers.WWWAuthenticate = "Basic realm=\"Admin\", charset=\"UTF-8\"";
            return Results.Text("Please sign in with the admin password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(http.RequestAborted);
            var rows = await db.SavedQuestions
                .AsNoTracking() // We only read here, so EF doesn't need to watch for changes.
                .OrderByDescending(row => row.Id)
                .Take(MaxRows)
                .ToListAsync(http.RequestAborted);
            return Results.Content(BuildHtml(rows), "text/html; charset=utf-8");
        }
        catch (Exception ex) when (!http.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not read the saved questions.");
            return Results.Text("The database isn't available. See the server log.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    // The browser sends "Basic " plus base64 of "username:password". We ignore the username.
    private static bool IsOwner(HttpRequest request, string? adminPassword)
    {
        if (string.IsNullOrWhiteSpace(adminPassword)) return false; // No password set up: stay locked.
        if (!AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header)
            || !"Basic".Equals(header.Scheme, StringComparison.OrdinalIgnoreCase)) return false;

        var bytes = new byte[header.Parameter?.Length ?? 0];
        if (!Convert.TryFromBase64String(header.Parameter ?? "", bytes, out var length)) return false;

        var parts = Encoding.UTF8.GetString(bytes, 0, length).Split(':', 2);
        // This comparison always takes the same time, so timing gives no hints about the password.
        return parts.Length == 2 && CryptographicOperations.FixedTimeEquals(Hash(parts[1]), Hash(adminPassword));
    }

    private static byte[] Hash(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));

    private static string BuildHtml(List<SavedQuestion> rows)
    {
        var html = new StringBuilder("""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>Saved questions</title>
              <style>
                body { margin: 0 auto; max-width: 1000px; padding: 16px; font: 16px/1.5 system-ui, sans-serif; color: #1f2933; background: #f7f8fa; }
                table { width: 100%; border-collapse: collapse; background: white; }
                th, td { padding: 10px; border: 1px solid #d5dae1; text-align: left; vertical-align: top; }
                td { white-space: pre-wrap; overflow-wrap: anywhere; }
                td:first-child { white-space: nowrap; }
              </style>
            </head>
            <body>
              <h1>Saved questions</h1>

            """);

        if (rows.Count == 0)
        {
            html.Append("<p>No questions saved yet.</p>");
        }
        else
        {
            html.Append($"<p>Newest first, up to {MaxRows}.</p>");
            html.Append("<table><tr><th>Time (UTC)</th><th>Question</th><th>Answer</th></tr>");
            foreach (var row in rows)
            {
                // HtmlEncode shows visitors' text as plain text, so it can never run as code here.
                html.Append($"<tr><td>{row.AskedAtUtc:yyyy-MM-dd HH:mm:ss}</td>")
                    .Append($"<td>{WebUtility.HtmlEncode(row.Question)}</td>")
                    .Append($"<td>{WebUtility.HtmlEncode(row.Answer)}</td></tr>\n");
            }
            html.Append("</table>");
        }

        return html.Append("\n</body>\n</html>").ToString();
    }
}
