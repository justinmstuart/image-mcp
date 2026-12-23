# AGENTS.md

## Project overview

Image MCP is a C#/.NET 11 Model Context Protocol (MCP) server and CLI for searching images through the Unsplash API. It communicates with MCP clients over stdio and exposes the `search_images` tool; the CLI supports `image-mcp search "<query>"` as well as `--help` and `--version`. Configuration comes from `ImageApi:BaseUrl` and the required `ImageApi:ClientId` (`ImageApi__ClientId` in the environment).

## Repository map

- `Program.cs`: startup mode selection (CLI vs MCP server), logging, service registration, and MCP stdio transport.
- `Tools/ImageSearchTools.cs`: `search_images` tool implementation, URL construction, result mapping, and error results.
- `Models/`: image, URL-variant, size, and result DTOs.
- `Extensions/HttpClientExt.cs`: HTTP GET and JSON parsing helpers.
- `Options/ImageApiOptions.cs`: configuration options and validation.
- `Utils/ProgramUtils.cs`: shared serializer options, `HttpClient` creation, logging, and service wiring.
- `Cli/`: CLI argument parsing, help/version text, and command runner.
- `image-mcp.Tests/`: xUnit tests and in-process HTTP test helpers.
- `appsettings.example.json`: example configuration; local `appsettings.json` is gitignored.
- `.github/workflows/ci.yml`: required restore, build, and test sequence.
- `.github/workflows/release.yml`, `.github/workflows/nuget.yml`: release and NuGet publishing workflows.
- `README.md`: installation, configuration, tool reference, and development documentation.

## Setup and development commands

Use the .NET 11 SDK or later. Run commands from the repository root:

```bash
dotnet restore image-mcp.sln
dotnet build image-mcp.sln --no-restore
dotnet test image-mcp.sln --no-build --verbosity normal
```

For local CLI runs, configure the API key with an environment variable (or user secrets with `DOTNET_ENVIRONMENT=Development`):

```bash
export ImageApi__ClientId="your-unsplash-api-key"
dotnet run -- search "nature"
```

Build the NuGet package locally with:

```bash
dotnet pack image-mcp.csproj -c Release -o dist
```

## Coding conventions and safeguards

- Follow `.editorconfig` and the existing C# style: four-space indentation, file-scoped namespaces, nullable reference types, and implicit usings.
- Stdout is reserved for MCP protocol messages. Never use `Console.WriteLine` for diagnostics; log to stderr through the configured logger or `Console.Error`.
- Do not commit `appsettings.json`, `.env`, user secrets, API keys, `bin/`, `obj/`, test results, or other generated/local artifacts.
- Treat the Unsplash API key as a secret: never commit or log it. Current request construction sends `client_id` in the query string (covered by tests); avoid adding new credential leaks, and prefer `Authorization: Client-ID ...` when changing request code.
- When changing HTTP calls, accept and pass `CancellationToken` values and use explicit timeouts rather than relying on the long default. Current helpers do neither.
- When changing error handling, return stable, safe tool errors and log detailed exception information server-side. Current catch blocks expose `ex.Message` and tests assert `Error:` output, so update tests and documentation intentionally if sanitizing.
- Keep JSON parsing defensive for new or changed paths (current code uses `GetProperty`/deserialization inside a catch-all), preserve the `perPage` bounds validation, and keep unit tests off the live Unsplash API.
- Keep `README.md` in sync when tools, configuration, response fields, CLI behavior, or build requirements change.

## Testing guidance

- Tests use xUnit under `image-mcp.Tests/` with in-process `HttpMessageHandler` fakes and `OneShotHttpServer` helpers.
- Add or update tests for every behavior change, including query construction, credential placement, error handling, cancellation/timeout behavior, CLI output, and configuration validation.
- Unit tests must not require network access or a real API key.
- Run the full restore, build, and test sequence above before finishing.

## Adversarial review workflow

Self-review is not sufficient. Before finishing any change:

1. Run the relevant build and test commands.
2. Spawn one or more fresh adversarial reviewer subagent(s) with the diff, changed files, and issue context. Ask them to try to break the change: credential leakage, MCP stdio protocol interference, cancellation/timeout bugs, malformed API responses, CLI/MCP behavior mismatches, workflow permission or publishing risks, regressions, and missing tests.
3. Address every finding, or explicitly document why a finding is not applicable or is out of scope.
4. Rerun the restore, build, and test commands after making fixes.
5. Do not report the change as complete until the adversarial review is finished and its findings are resolved or documented.

## Contribution checklist

Before submitting a change:

1. Review the diff for unrelated edits, generated files, and local configuration.
2. Confirm documentation and tests reflect any changed behavior.
3. Run `dotnet restore image-mcp.sln`, `dotnet build image-mcp.sln --no-restore`, and `dotnet test image-mcp.sln --no-build --verbosity normal`.
4. Complete the adversarial review workflow above.
5. Use concise conventional commit messages, such as `docs: add agent instructions` or `fix: keep API credentials out of request URLs`.
6. Reference the relevant GitHub issue in the pull request. External pull requests require approval from `@justinmstuart` under `.github/workflows/require-owner-review.yml`.
