# Resume chatbot

[![Build and test](https://github.com/phani6271/resume-chatbot/actions/workflows/build-and-test.yml/badge.svg)](https://github.com/phani6271/resume-chatbot/actions/workflows/build-and-test.yml)

A chat page where recruiters can ask questions about my resume and get answers straight away.
Claude answers using only the facts in [`resume.md`](resume.md). If the answer isn't there, it says "I don't know" instead of guessing.

> **Screenshot coming soon.**
<!-- To add one: save it as docs/screenshot.png, then replace the line above with ![The chat page](docs/screenshot.png) -->

## Features

- **Streaming answers:** text appears word by word as Claude writes it.
- **Remembers the chat:** follow-up questions like "and before that?" work. Each chat is forgotten after an hour without questions.
- **Says "I don't know":** answers come only from the resume, never from guesses.
- **Admin page:** a password-protected `/admin` page lists every question and answer.
- **Rate limits:** each visitor can ask up to 30 questions per 10 minutes, which keeps API costs under control.

## Tech used

| Area | Technology |
|---|---|
| Language and web server | C#, ASP.NET Core (.NET 10) |
| AI | Claude API, through the official `Anthropic` C# SDK |
| Database | Entity Framework Core, SQL Server |
| Tests and automation | xUnit, GitHub Actions (builds and tests every push and pull request) |

## Run it in a Codespace

1. Add the three secrets below. On GitHub, go to **Settings → Codespaces → Secrets → New secret**, and give each one access to this repository.
2. Click **Code → Codespaces → Create codespace**. SQL Server starts by itself. The first time takes a few minutes.
3. In the terminal, run:

   ```bash
   dotnet run
   ```

4. Open port **5229** from the **Ports** tab.

If you add or change a secret later, stop and restart the Codespace so it picks up the change.

| Secret | What to put in it |
|---|---|
| `ANTHROPIC_API_KEY` | An API key from [platform.claude.com](https://platform.claude.com) |
| `CONNECTIONSTRINGS__DEFAULT` | `Server=localhost,1433;Database=ResumeChatbot;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True` |
| `ADMIN_PASSWORD` | A long password for the `/admin` page |

- **Database password:** use 16 or more letters and digits, with upper and lower case. `-` and `_` are also fine. Other characters can break the connection string.
- **Without the database secret,** the chat still works, but questions aren't saved.
- **Never put secrets in a file** in this repository. The app reads them from environment variables.

### Using it

- **Admin page:** add `/admin` to the address. Type anything as the username and your `ADMIN_PASSWORD` as the password.
- **Changing the resume:** edit `resume.md`, then click **New chat**. No restart is needed. The repository is public, so leave out your phone number and home address.
- **Tests:** run `dotnet test`. The tests are free and need no secrets: they never call Claude or use your database.

## How it works

The page sends each question to `POST /api/chat`. The server sends Claude a set of rules, the resume and the chat so far, then streams the answer back to the page.

| File | Purpose |
|---|---|
| `Program.cs` | Starts the web server, checks questions and sets the rate limits |
| `ResumeChat.cs` | Talks to Claude and keeps each chat's history |
| `ChatDb.cs`, `Migrations/` | The database table of saved questions |
| `AdminPage.cs` | The private `/admin` page |
| `wwwroot/index.html` | The chat page |
| `tests/` | xUnit tests |
| `.devcontainer/` | Sets up the Codespace and starts SQL Server |

## Changing the database password

SQL Server only reads its password the first time its container is created. To change it, update the secret and restart the Codespace. Then run the commands below. **They delete all saved questions.**

```bash
docker rm -f sqlserver
docker volume rm sqlserver-data
bash .devcontainer/start-sql.sh
```

## Before making it public

- Host it somewhere that's always on. A Codespace only runs while it's open.
- If the host puts a proxy on another machine in front of the app, add that proxy to `ForwardedHeadersOptions` in `Program.cs`. Otherwise all visitors share one rate limit.
- Set a spending limit on your Anthropic account. Every question costs money, and the rate limit counts per IP address, so it can be worked around.
