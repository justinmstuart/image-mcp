# Image MCP Server

[![CI](https://github.com/justinmstuart/image-mcp/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/justinmstuart/image-mcp/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/justinmstuart/image-mcp)](https://github.com/justinmstuart/image-mcp/releases/latest)
[![NuGet](https://img.shields.io/nuget/v/image-mcp)](https://www.nuget.org/packages/image-mcp)

> **Ask your AI assistant to find the perfect image.**

A Model Context Protocol (MCP) server for searching images using the Unsplash API. This server lets AI assistants find, fetch, and describe photos directly from Unsplash through a single `search_images` tool.

## Table of Contents

- [Demo](#demo)
- [Prerequisites](#prerequisites)
- [Installation](#installation)
- [Configure your MCP client](#configure-your-mcp-client)
- [CLI Mode](#cli-mode)
- [Example prompts and output](#example-prompts-and-output)
- [Configuration](#configuration)
- [Tools Available](#tools-available)
- [Claude Tool Selection](#claude-tool-selection)
- [Development](#development)
- [Configuration Validation](#configuration-validation)
- [Files Not Committed to Source Control](#files-not-committed-to-source-control)
- [Getting an Unsplash API Key](#getting-an-unsplash-api-key)
- [Contributing](#contributing)
- [License](#license)

## Demo

<img src="docs/demo.png" alt="Terminal demo: a user asks for a photo of a misty mountain sunrise, the search_images tool is called with that query, and the JSON result shows Unsplash image URLs, the description 'Orange clouds over mountains', and alt text about mountains with cloudy skies during golden hour." width="720">

*Terminal demo using real `search_images` output, formatted and trimmed for readability. The tool returns the full result list as JSON.*

## Prerequisites

- An MCP-compatible client (e.g., Claude Desktop, Cline, etc.)
- **For installing as a .NET tool (NuGet):** [.NET 11 SDK](https://dotnet.microsoft.com/download) or later (the tool is framework-dependent and runs on the .NET 11 runtime or later)
- **For prebuilt releases:** no .NET runtime needed (self-contained)
- **For building from source:** [.NET 11 SDK](https://dotnet.microsoft.com/download) or later
- An Unsplash API access key ([Get one here](https://unsplash.com/developers))

## Installation

### Option A: Install as a .NET tool (recommended)

If you have the .NET 11 SDK or later, this is a one-line install:

```bash
dotnet tool install --global image-mcp
```

This puts an `image-mcp` command on your PATH (restart your terminal if it was open during the install). The tool is framework-dependent and runs on the .NET 11 runtime or later.

The tool requires an Unsplash API key at startup, configured with the `ImageApi__ClientId` environment variable (see [Configuration](#configuration)). The Unsplash API base URL is built in, so no configuration file is needed.

Update the tool with `dotnet tool update --global image-mcp`, or remove it with `dotnet tool uninstall --global image-mcp`.

Then configure your MCP client to run the `image-mcp` command (see [Configure your MCP client](#configure-your-mcp-client)).

### Option B: Download a prebuilt release

Self-contained single-file builds are published for Windows and Linux, so no .NET runtime is required. On macOS, use the .NET tool or build from source.

1. Download the latest zip for your platform from the [GitHub Releases](https://github.com/justinmstuart/image-mcp/releases/latest) page:
   - Windows (x64): `image-mcp-win-x64.zip`
   - Windows (ARM64): `image-mcp-win-arm64.zip`
   - Linux (x64): `image-mcp-linux-x64.zip`
   - Linux (ARM64): `image-mcp-linux-arm64.zip`
2. Extract the archive to a folder you want to keep the server in (for example `C:\Tools\image-mcp\` or `~/tools/image-mcp/`).
3. The extracted folder contains the `image-mcp` executable and an `appsettings.json` with the Unsplash `BaseUrl` preset and a placeholder `ClientId`. Replace the placeholder in `appsettings.json` or leave it and pass `ImageApi__ClientId` through your MCP client's `env` block.
4. On Linux, make the binary executable after extracting:

   ```bash
   chmod +x ./image-mcp
   ```

5. Configure your MCP client to run the downloaded executable.

Release builds are produced by pushing a `v*` tag or running the **Build Release** workflow manually.

### Option C: Build from source

1. Clone the repository
2. Configure your Unsplash API key using one of the methods described in [Configuration](#configuration)
3. Build the project:
   ```bash
   dotnet build
   ```
4. Run the server:
   ```bash
   dotnet run
   ```

## Configure your MCP client

### Using the .NET global tool (NuGet install)

After `dotnet tool install --global image-mcp`, the `image-mcp` command is on your PATH and works from any working directory. Pass your Unsplash API key in the client's `env` block:

```json
{
  "mcpServers": {
    "image-mcp": {
      "command": "image-mcp",
      "args": [],
      "env": {
        "ImageApi__ClientId": "your-unsplash-api-key"
      }
    }
  }
}
```

Restart your MCP client after installing or updating the tool.

### Using a source checkout

Use an absolute path so the client can start the server regardless of its own working directory:

```json
{
  "mcpServers": {
    "image-mcp": {
      "command": "dotnet",
      "args": ["run", "--project", "C:\\path\\to\\image-mcp\\image-mcp.csproj"],
      "env": {
        "ImageApi__ClientId": "your-unsplash-api-key"
      }
    }
  }
}
```

### Using a prebuilt release executable

```json
{
  "mcpServers": {
    "image-mcp": {
      "command": "/absolute/path/to/image-mcp",
      "args": [],
      "env": {
        "ImageApi__ClientId": "your-unsplash-api-key"
      }
    }
  }
}
```

Restart your MCP client after updating the configuration. For Claude Desktop, edit `claude_desktop_config.json` (`%APPDATA%\Claude\` on Windows, `~/Library/Application Support/Claude/` on macOS, `~/.config/Claude/` on Linux).

With no arguments, `image-mcp` starts in MCP server mode over stdio.

## CLI Mode

`image-mcp` also supports one-shot CLI commands. After installing the global tool:

```bash
image-mcp search "nature"
image-mcp --version
image-mcp --help
```

From a source checkout:

```bash
dotnet run -- search "nature"
dotnet run -- --version
dotnet run -- --help
```

- Search output is printed as JSON to stdout using the tool's default options (10 results with `regular` and `thumb` URLs).
- Command errors are written to stderr and return a non-zero exit code.
- Running without arguments starts the MCP server mode.

## Example prompts and output

**Prompt:** "Find a photo of a misty mountain sunrise"

Trimmed `search_images` response with default options (one of 10 results; URL query strings abbreviated for readability). By default each result includes only the `regular` and `thumb` URL variants, and fields with no value are omitted:

```json
[
  {
    "urls": {
      "regular": "https://images.unsplash.com/photo-1444090542259-0af8fa96557e?crop=entropy&cs=tinysrgb&...&w=1080",
      "thumb": "https://images.unsplash.com/photo-1444090542259-0af8fa96557e?...&w=200"
    },
    "description": "Orange clouds over mountains",
    "altDescription": "landscape photography of mountains with cloudy skies during golden hour"
  }
]
```

Pass `includeAllUrls: true` to return all five Unsplash URL variants (`raw`, `full`, `regular`, `small`, `thumb`), or `perPage` (1–30) to change the number of results.

## Configuration

The only required setting is your Unsplash API `ClientId`. The API base URL has a built-in default (`https://api.unsplash.com/`), so you normally do not need to configure it.

The API key should **never be committed to source control**. You can configure it using one of the following methods:

### Method 1: Environment Variables (Recommended for the NuGet tool, MCP clients, and CI)

This is the portable method for the installed `image-mcp` tool. Set it in your MCP client's `env` block or in your shell:

**Windows (PowerShell):**

```powershell
$env:ImageApi__ClientId="your-unsplash-api-key"
```

**Windows (Command Prompt):**

```cmd
set ImageApi__ClientId=your-unsplash-api-key
```

**Linux/macOS:**

```bash
export ImageApi__ClientId="your-unsplash-api-key"
```

You can also override the endpoint with `ImageApi__BaseUrl` if needed.

### Method 2: User Secrets (Recommended for Local Development from Source)

This works from a source checkout and is not needed for the NuGet-installed tool:

```bash
dotnet user-secrets set "ImageApi:ClientId" "your-unsplash-api-key"
```

### Method 3: Local appsettings.json (Alternative for Local Development from Source)

Create or edit `appsettings.json` in the repository root (this file is already in `.gitignore`):

```json
{
  "ImageApi": {
    "BaseUrl": "https://api.unsplash.com/",
    "ClientId": "your-unsplash-api-key"
  }
}
```

Local `appsettings.json` is copied to the build output for `dotnet run`, but is never included in published or packed output.

### Method 4: launchSettings.json (For Visual Studio/VS Code)

Edit `Properties/launchSettings.json` (this file is already in `.gitignore`) and replace the placeholder:

```json
{
  "profiles": {
    "image-mcp": {
      "commandName": "Project",
      "environmentVariables": {
        "ImageApi__ClientId": "your-unsplash-api-key"
      }
    }
  }
}
```

### Configuration Structure

The application expects the following configuration:

```json
{
  "ImageApi": {
    "BaseUrl": "https://api.unsplash.com/",
    "ClientId": "your-api-key"
  }
}
```

- **BaseUrl**: The Unsplash API base URL. Optional; defaults to `https://api.unsplash.com/`.
- **ClientId**: Your Unsplash API access key (required; configure using one of the methods above).

## Tools Available

- **search_images**: Search for images, photos, or pictures using the Unsplash API. Returns an array of image results with URLs and descriptions.
  - `query` (string, required): The search query describing the images to find.
  - `perPage` (integer, optional, default `10`, range 1–30): Number of results to return. The tool description tells models to use a small value (1–3) when only one image or a few options are needed, since every result costs model context.
  - `includeAllUrls` (boolean, optional, default `false`): When `false`, each result includes only the `regular` (1080px-wide) and `thumb` (200px) URL variants. Set to `true` to return all five Unsplash URL variants (`raw`, `full`, `regular`, `small`, `thumb`).

## Claude Tool Selection

Claude and other LLM clients choose which tool to invoke based on the tool's `Description`. To ensure Claude prefers the Image MCP server over its built-in web search when handling image-related requests, the `search_images` tool description explicitly states:

- When to use this tool (any request to find, fetch, show, or search for images, photos, or pictures)
- That it should be preferred over web search for image-related requests

If you observe Claude defaulting to web search instead of this tool, verify that the MCP server is connected and that the tool description is visible to the model via `tools/list`.

## Development

### Packing the .NET Tool

The NuGet package is built and published by the **Publish NuGet tool** workflow whenever a `v*` tag is pushed. Publishing uses NuGet **Trusted Publishing** (GitHub Actions OIDC): the workflow exchanges a short-lived GitHub token for a temporary NuGet API key, so no NuGet secret is stored in the repository. The matching nuget.org policy is recorded in [`.github/repository-metadata.md`](.github/repository-metadata.md).

To publish an already-tagged version from `main` without cutting a new tag, run the workflow manually with `publish_version` set:

```bash
gh workflow run nuget.yml --ref main -f publish_version=1.0.0
```

To build the same package locally:

```bash
dotnet pack image-mcp.csproj -c Release -o dist
```

Local `appsettings*.json` files are excluded from the package. The test project lives in `image-mcp.Tests/`:

```bash
dotnet test
```

## Configuration Validation

The application validates that all required configuration values are present at startup. If the `ClientId` is missing or invalid, the MCP server fails to start with a clear error message. Set `ImageApi__ClientId` before launching the server.

## Files Not Committed to Source Control

The following files contain sensitive information and are excluded from version control via `.gitignore`:

- `appsettings.json`
- `appsettings.Development.json`
- `appsettings.*.json` (except `appsettings.example.json`)
- `Properties/launchSettings.json`

Local `appsettings*.json` files are also excluded from publish and pack output so they are never bundled into the NuGet package.

## Getting an Unsplash API Key

1. Go to [https://unsplash.com/developers](https://unsplash.com/developers)
2. Create a new application
3. Copy your "Access Key" and use it as your `ClientId` in the configuration

## Contributing

Contributions are welcome! Please open an issue or pull request to discuss significant changes.

## License

This project is licensed under the [MIT License](LICENSE).
