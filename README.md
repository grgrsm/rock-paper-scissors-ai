# Duel of Moves

Single-player generalized Rock-Paper-Scissors (ASP.NET Core MVC, .NET 10). No accounts, no stored state.

## Run locally
```
dotnet run
```
Optional help-bot model: copy `.env_example` to `.env`, fill in `LLM_API_KEY`, then export the variables
(`set -a; source .env; set +a`) before `dotnet run`. Without a key the help bot is unavailable. Limits and URLs live in `appsettings.json`; any of them can be overridden by an environment variable of the same name.

## Deploy to Render
1. Create a **Web Service** from this repository, runtime **Docker** (uses `Dockerfile`).
2. In **Environment**, add `LLM_API_KEY` (and optionally `LLM_MODEL`, `LLM_BASE_URL`).

## How fairness works
The server picks its move and a random 256-bit key, and shows `HMAC-SHA256(key, moveName)` before you choose.
The move and key travel in an encrypted token (ASP.NET Data Protection) held by your browser, so the server stores nothing.
After your move the key is revealed and the page recomputes the HMAC to compare it with the code shown earlier.
Note: Data Protection keys are in-memory on Render, so a round that spans a server restart simply starts again.
