# Security Policy

## Supported versions

image-mcp is actively developed. Security fixes land on `main` and ship with the next release where releases exist.

| Version | Supported |
| --- | --- |
| Latest release | ✅ |
| `main` | ✅ |
| Older releases | ❌ |

## Reporting a vulnerability

Please do not open a public issue for security problems. Report privately through GitHub's **Report a vulnerability** form:

<https://github.com/justinmstuart/image-mcp/security/advisories/new>

Include how you found the issue and, if you can, the exact steps or configuration that triggers it. Expect a response within a few days.

## Scope notes

- The server talks to the Unsplash API over HTTPS and communicates with MCP clients over local stdio.
- Configure the Unsplash access key with user secrets or `ImageApi__ClientId`; never commit `appsettings.json`, `appsettings.Development.json`, or API keys. `appsettings.example.json` contains only placeholder values.
