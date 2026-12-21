# Resume chatbot

A small ASP.NET Core web app where recruiters can ask questions about a resume.
Claude answers using only `resume.md`, and says "I don't know" when the answer isn't there.

## Set up the API key (once)

1. Create an API key at [platform.claude.com](https://platform.claude.com).
2. On GitHub, open **Settings → Codespaces → Secrets → New secret**.
3. Name it `ANTHROPIC_API_KEY`, paste the key, and give this repository access.
4. Stop and restart the Codespace.

Never put the key in a file in this repository.

## Add your resume

Replace everything in `[square brackets]` in `resume.md`, and delete sections you don't need.
If this repository is public, so is `resume.md`: leave out your phone number and home address.

After editing, click **New chat** on the page. No restart is needed.

## Run it

```bash
dotnet run
```

Open the forwarded port (5229) from the **Ports** tab in Codespaces. Press Ctrl+C to stop.

## How it works

| File | Purpose |
|---|---|
| `Program.cs` | Starts the web server and receives questions |
| `ResumeChat.cs` | Sends the rules, resume and chat history to Claude, and streams the answer back |
| `wwwroot/index.html` | The chat page |
| `resume.md` | The only facts the bot may use |

Chats are kept in memory: they disappear after an hour without questions, or when the app restarts.

## Before making it public

Add hosting, per-visitor rate limiting, and a spending limit on your API account. Every question costs money.
