# Resume chatbot

A small ASP.NET Core web app where recruiters can ask questions about a resume.
Claude answers using only `resume.md`, and says "I don't know" when the answer isn't there.

## Set up the API key (once)

1. Create an API key at [platform.claude.com](https://platform.claude.com).
2. On GitHub, open **Settings → Codespaces → Secrets → New secret**.
3. Name it `ANTHROPIC_API_KEY`, paste the key, and give this repository access.
4. Stop and restart the Codespace.

Never put the key in a file in this repository.

## Set up the database (once)

Questions and answers are saved in SQL Server, which runs in a container inside the Codespace.

1. Make up a database password: 16 or more characters, with upper case, lower case and digits.
   Use only letters, digits, `-` and `_`, because other characters can break the connection string.
2. Add two more Codespaces secrets, the same way as the API key:

   | Name | Value |
   |---|---|
   | `CONNECTIONSTRINGS__DEFAULT` | `Server=localhost,1433;Database=ResumeChatbot;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True` |
   | `ADMIN_PASSWORD` | A different long password, for the `/admin` page |

3. Stop and restart the Codespace, so it can see the secrets.
4. Press F1 and run **Codespaces: Rebuild Container**. The first start takes a few minutes.

The two underscores in the name mean `:` to .NET, so the app reads it as `ConnectionStrings:Default`.
`TrustServerCertificate=True` is fine only because the database is on the same machine as the app.

To check that SQL Server is running, use `docker ps`. To start it by hand, use `bash .devcontainer/start-sql.sh`.

Saved questions survive a restart. Deleting the Codespace deletes them, and a full rebuild may too.

### Changing the database password

SQL Server only reads the password when its container is first created. To change it later, update the secret,
restart the Codespace, then start again with an empty database. **This deletes all saved questions:**

```bash
docker rm -f sqlserver
docker volume rm sqlserver-data
bash .devcontainer/start-sql.sh
```

## Add your resume

Replace everything in `[square brackets]` in `resume.md`, and delete sections you don't need.
If this repository is public, so is `resume.md`: leave out your phone number and home address.

After editing, click **New chat** on the page. No restart is needed.

## Run it

```bash
dotnet run
```

Open the forwarded port (5229) from the **Ports** tab in Codespaces. Press Ctrl+C to stop.

To see the saved questions, add `/admin` to the end of the address. Type anything as the username,
and your `ADMIN_PASSWORD` as the password.

## Test it

```bash
dotnet test
```

The tests are free and need no setup. They never call Claude, and they use a temporary database instead of yours.

## How it works

| File | Purpose |
|---|---|
| `Program.cs` | Starts the web server and receives questions |
| `ResumeChat.cs` | Sends the rules, resume and chat history to Claude, and streams the answer back |
| `ChatDb.cs` | Describes the database table of saved questions |
| `AdminPage.cs` | The private `/admin` page |
| `Migrations/` | Generated code that creates the table |
| `.devcontainer/` | Sets up the Codespace and starts SQL Server |
| `wwwroot/index.html` | The chat page |
| `tests/` | Automated tests |
| `resume.md` | The only facts the bot may use |

The chat Claude remembers is kept in memory: it disappears after an hour without questions, or when the app restarts.
The database keeps a separate, permanent copy for you to read.

## Before making it public

Add hosting, and a spending limit on your API account. Every question costs money.

The app already limits each visitor (by IP address) to 30 questions per 10 minutes, and `/admin` to 10 requests per minute.
You can change these numbers in `Program.cs`. If your host puts a proxy on a different machine in front of the app,
add that proxy to `ForwardedHeadersOptions`. Otherwise all visitors share one limit.
