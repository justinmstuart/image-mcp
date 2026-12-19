# Image MCP Server

[![CI](https://github.com/justinmstuart/image-mcp/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/justinmstuart/image-mcp/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/justinmstuart/image-mcp)](https://github.com/justinmstuart/image-mcp/releases/latest)

A Model Context Protocol (MCP) server for searching images using the Unsplash API.

## Prerequisites

- .NET 11 SDK or later (only needed to build from source; prebuilt releases are self-contained)
- An Unsplash API access key ([Get one here](https://unsplash.com/developers))

## Configuration

This project requires an Unsplash API client ID to function. The API key should **never be committed to source control**. You can configure it using one of the following methods:

### Method 1: User Secrets (Recommended for Local Development)

This is the most secure method for local development:

```bash
dotnet user-secrets set "ImageApi:ClientId" "your-unsplash-api-key"
```

### Method 2: Environment Variables (Recommended for Production/CI)

Set the environment variable using the double-underscore notation:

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

### Method 3: appsettings.Development.json (Alternative for Local Development)

Create a file named `appsettings.Development.json` (this file is already in `.gitignore`):

```json
{
  "ImageApi": {
    "ClientId": "your-unsplash-api-key"
  }
}
```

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

## Configuration Structure

The application expects the following configuration:

```json
{
  "ImageApi": {
    "BaseUrl": "https://api.unsplash.com/",
    "ClientId": "your-api-key"
  }
}
```

- **BaseUrl**: The Unsplash API base URL (preset to `https://api.unsplash.com/` in `appsettings.json`)
- **ClientId**: Your Unsplash API access key (must be configured using one of the methods above)

## Installation

### Option A: Download a prebuilt release (recommended)

Self-contained single-file builds are published for Windows and Linux, so no .NET runtime is required. On macOS, [build from source](#option-b-build-from-source).

1. Download the latest zip for your platform from the [GitHub Releases](https://github.com/justinmstuart/image-mcp/releases/latest) page (or from a manual run of the **Build Release** workflow in GitHub Actions):
   - Windows (x64): `image-mcp-win-x64.zip`
   - Windows (ARM64): `image-mcp-win-arm64.zip`
   - Linux (x64): `image-mcp-linux-x64.zip`
   - Linux (ARM64): `image-mcp-linux-arm64.zip`
2. Extract the archive to a folder you want to keep the server in (for example `C:\Tools\image-mcp\` or `~/tools/image-mcp/`).
3. The extracted folder contains the `image-mcp` executable and an `appsettings.json` with the Unsplash `BaseUrl` preset and a placeholder `ClientId`. Replace the placeholder in `appsettings.json` or leave it and pass `ImageApi__ClientId` through your MCP client's `env` block (see [Configure Your MCP Client](#configure-your-mcp-client)).
4. On Linux, make the binary executable after extracting:

   ```bash
   chmod +x ./image-mcp
   ```

5. Configure your MCP client to run the downloaded executable (see [Configure Your MCP Client](#configure-your-mcp-client)).

Release builds are produced by pushing a `v*` tag or running the **Build Release** workflow manually. Each zip contains the executable, its symbols file, and `appsettings.json`.

### Option B: Build from source

1. Clone the repository
2. Configure your Unsplash API key using one of the methods above
3. Build the project:
   ```bash
   dotnet build
   ```
4. Run the server:
   ```bash
   dotnet run
   ```

For a source checkout, copy `appsettings.example.json` to `appsettings.json` (or set `ImageApi__BaseUrl`) so the Unsplash base URL is configured; `appsettings.json` is gitignored.

## Configure Your MCP Client

Add the server to your MCP client configuration. Use absolute paths so the client can start the server regardless of its working directory, and pass `ImageApi__ClientId` through the client's `env` block (or configure it in `appsettings.json` beside the executable).

**Using `dotnet run` (source checkout):**

```json
{
  "mcpServers": {
    "image-search": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "/absolute/path/to/image-mcp/image-mcp.csproj"
      ],
      "env": {
        "ImageApi__ClientId": "your-unsplash-api-key"
      }
    }
  }
}
```

**Using a built executable:**

```json
{
  "mcpServers": {
    "image-search": {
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

## CLI Mode (Basic)

This project also supports a basic CLI command for one-shot searches.

```bash
dotnet run -- search "nature"
```

You can also run:

```bash
dotnet run -- --version
dotnet run -- --help
```

- Output is printed as JSON to stdout.
- Command errors are written to stderr and return a non-zero exit code.
- Running without arguments still starts the MCP server mode.

## Configuration Validation

The application validates that all required configuration values are present at startup. If the `ClientId` is missing or invalid, the application will fail to start with a clear error message.

## Files Not Committed to Source Control

The following files contain sensitive information and are excluded from version control via `.gitignore`:

- `appsettings.Development.json`
- `appsettings.*.json` (except `appsettings.example.json`)
- `Properties/launchSettings.json`

## Getting an Unsplash API Key

1. Go to [https://unsplash.com/developers](https://unsplash.com/developers)
2. Create a new application
3. Copy your "Access Key" and use it as your `ClientId` in the configuration

## Tools Available

- **search_images**: Search for images, photos, or pictures using the Unsplash API. Returns an array of image results with URLs and descriptions.

## Claude Tool Selection

Claude and other LLM clients choose which tool to invoke based on the tool's `Description`. To ensure Claude prefers the Image MCP server over its built-in web search when handling image-related requests, the `search_images` tool description explicitly states:

- When to use this tool (any request to find, fetch, show, or search for images, photos, or pictures)
- That it should be preferred over web search for image-related requests

If you observe Claude defaulting to web search instead of this tool, verify that the MCP server is connected and that the tool description is visible to the model via `tools/list`.

## Contributing

Contributions are welcome! Please open an issue or pull request to discuss significant changes.

## License

This project is licensed under the [MIT License](LICENSE).
