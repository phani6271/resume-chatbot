# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

A single-page ASP.NET Core (.NET 10) chatbot that answers recruiters' questions using only `resume.md`, through the official `Anthropic` NuGet SDK. The owner is learning: keep the code small, with short plain-language comments, and explain changes simply.

## Commands

```bash
dotnet build
dotnet run      # http://localhost:5229 (port set in Properties/launchSettings.json)
```

After changing `ChatDb.cs`, create a migration (it is applied when the app starts):

```bash
dotnet tool restore
dotnet ef migrations add DescribeTheChange
```

Run the tests. They are free: they never call Claude or touch SQL Server.

```bash
dotnet test
```

There is no linter. `wwwroot/index.html` has no build step.

Ask a question without the page (`conversationId` must be a non-empty GUID; reuse it for follow-ups):

```bash
curl -N localhost:5229/api/chat -H 'content-type: application/json' \
  -d '{"conversationId":"11111111-1111-1111-1111-111111111111","message":"What are their skills?"}'
```

This calls the real API and costs money. To test streaming, history or error handling for free, set `ANTHROPIC_BASE_URL` to a local fake server that returns Messages API server-sent events. `ANTHROPIC_API_KEY` must still be set, but any value works.

The real `ANTHROPIC_API_KEY` comes from a GitHub Codespaces secret. After it is added or changed, the Codespace needs a restart. `CONNECTIONSTRINGS__DEFAULT` and `ADMIN_PASSWORD` are set the same way.

Never put API keys or connection strings in code or any other committed file. Read them from environment variables.

## Architecture

`wwwroot/index.html` → `POST /api/chat` (`Program.cs`) → `ResumeChat.AskAsync` (`ResumeChat.cs`) → Claude. Text streams back the same way, as plain `text/plain` chunks rather than JSON or SSE.

- **Errors are part of the answer text.** `AskAsync` writes friendly messages into the stream with status 200, because streaming may already have started. Only invalid input (400) and the rate limit (429) use error codes, and both send plain text the page can show. Details go to the server log, never to the page.
- **The browser owns the conversation ID; the server owns the history.** "New chat" just generates a new GUID. Conversations live in `IMemoryCache` with a one-hour sliding expiry, so an app restart clears them.
- **The system prompt is fixed when a conversation starts.** It is `Rules` plus the contents of `resume.md` at that moment, so resume edits need "New chat" but no restart. Don't change it mid-conversation: Claude's thinking blocks are tied to the exact conversation that produced them.
- **History is append-only and saved only after success.** The question and answer are added together, so failed, cancelled, refused or cut-off answers leave no trace. Answers are stored with all their content blocks (including thinking), not just the text.
- **One question at a time per conversation**, enforced by `Conversation.Lock`.
- **Rate limits are per IP address**, set in `Program.cs` for `/api/chat` and `/admin`, and kept in memory.
- **SQL Server is a write-only log for the chat.** Each successful question and answer is saved for `/admin`, but never read back into a conversation. If the database is missing or down, log it and keep the chat working.
- **`/admin` is for the owner only.** It uses HTTP Basic sign-in with `ADMIN_PASSWORD`, and stays locked when that isn't set. HTML-encode everything it shows, because visitors wrote it.
- **`.devcontainer/start-sql.sh` runs SQL Server** in a container each time the Codespace starts. It takes the password from the connection string, so there is only one copy.

## Model settings

`claude-opus-5-5` was chosen by the owner. It always uses thinking and rejects attempts to disable it; use `Effort` to trade speed against depth.

## Resume content

`resume.md` holds only facts from https://phani6271.github.io. Never invent or infer details. The repository is public, so don't add a phone number or home address. The bot treats text in `[square brackets]` as an unfilled placeholder.
