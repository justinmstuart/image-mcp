# Repository metadata

This file records repo settings that are not stored in git, so they can be reviewed and reapplied with GitHub CLI.

## About

- **Description:** An image search MCP server using the Unsplash API.
- **License:** MIT (detected by GitHub from `LICENSE`).

## Topics

- `ai`
- `csharp`
- `dotnet`
- `image-search`
- `llm`
- `mcp`
- `model-context-protocol`
- `unsplash`

## Social preview

The social preview card (issue #8) is tracked at [docs/social-preview.svg](../docs/social-preview.svg), since the uploaded image is a repository setting that is not stored in git. GitHub does not accept SVG directly: render it to a 1280x640 PNG (for example with headless Chrome/Edge: `msedge --headless --window-size=1280,640 --screenshot=social-preview.png docs/social-preview.svg`), then upload the PNG under **Settings → Social preview**.

Keep all content within x=150..1130 of the 1280x640 canvas: GitHub's settings preview box is 516x320 (about 1.61:1) and center-crops a 2:1 image, hiding roughly x<124 and x>1156. The current PNG was generated and uploaded from this SVG on 2026-12-19.

## NuGet trusted publishing

The `image-mcp` package is published with NuGet **Trusted Publishing** (GitHub Actions OIDC), so no NuGet API key is stored in the repository. [nuget.yml](workflows/nuget.yml) requests a short-lived GitHub OIDC token (`id-token: write`), exchanges it for a temporary NuGet API key via `NuGet/login@v1`, and pushes the package. nuget.org settings are not stored in git, so the policy is recorded here.

Policy (nuget.org → **Trusted Publishing**, owner `justinmstuart`):

- **Policy name:** `image-mcp GitHub Actions`
- **Package owner:** `justinmstuart`
- **Publisher:** GitHub Actions
- **Repository owner:** `justinmstuart`
- **Repository:** `image-mcp`
- **Workflow file:** `nuget.yml` (file name only)
- **Environment:** empty
- **Scopes:** Push new packages and package versions
- **Glob patterns and packages:** `image-mcp`

To recreate the policy: sign in at <https://www.nuget.org/account/trustedpublishing>, choose **Create**, and enter the values above. To publish an existing version from `main` without a new tag:

```bash
gh workflow run nuget.yml --ref main -f publish_version=1.0.0
```
