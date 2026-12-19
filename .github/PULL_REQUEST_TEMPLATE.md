## Summary

<!-- What changed and why. Reference the issue with "Closes #N" when one exists. -->

## Testing

<!-- How you verified the change. CI runs:

dotnet restore image-mcp.sln
dotnet build image-mcp.sln --no-restore
dotnet test image-mcp.sln --no-build --verbosity normal

-->

## Checklist

- [ ] Tests were added or updated for behavioral changes.
- [ ] `dotnet build` and `dotnet test` pass on the target framework.
- [ ] README configuration/install instructions were updated for user-facing changes.
- [ ] Nothing in server code writes to stdout (stdout is reserved for MCP protocol messages).
- [ ] No local artifacts are committed (`appsettings.json`, `bin/`, `obj/`, API keys).
