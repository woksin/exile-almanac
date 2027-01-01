# Ask your almanac over stdio

To ask on the almanac's own page with a model you run or choose, see [asking.md](asking.md).

Start the almanac as usual. From the repository root, build the bridge with `dotnet build ExileAlmanac.Mcp/ExileAlmanac.Mcp.csproj`. Find the full path to `ExileAlmanac.Mcp/bin/Debug/net11.0/ExileAlmanac.Mcp.dll`. The **Ask your almanac** page at `/ask` can fill and copy the configs below. Use the built DLL so any compiler or restore output cannot mix with MCP messages on stdout.

## Claude Desktop, Claude Code and pi

- **Claude Desktop:** Settings → Developer → Edit Config (`claude_desktop_config.json`). Quit and reopen Claude after saving.
- **Claude Code:** add to a trusted project's `.mcp.json`, restart Claude Code and approve the server when prompted. Check it with `/mcp`.
- **pi:** install the `pi-mcp-adapter` extension if you do not already have it. Add to an approved project's `.mcp.json` and reload. The adapter also supports global `~/.config/mcp/mcp.json`.

```json
{
  "mcpServers": {
    "exile-almanac": {
      "command": "dotnet",
      "args": ["/absolute/path/ExileAlmanac.Mcp/bin/Debug/net11.0/ExileAlmanac.Mcp.dll"]
    }
  }
}
```

## VS Code

Use **MCP: Open User Configuration** from the Command Palette, or edit `.vscode/mcp.json` in a trusted workspace. Start the server when VS Code asks.

```json
{
  "servers": {
    "exile-almanac": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["/absolute/path/ExileAlmanac.Mcp/bin/Debug/net11.0/ExileAlmanac.Mcp.dll"]
    }
  }
}
```

If a file already has servers, add just the `exile-almanac` entry. If your app cannot find `dotnet`, set `command` to the full path to that executable. ChatGPT's hosted connector cannot reach this local bridge.

## Address and access

The assistant launches `ExileAlmanac.Mcp` as a child process and talks to it on stdin/stdout. There is no MCP network listener or token. The bridge only sends GET requests to fixed read-only Arc query paths. It does not use a proxy, resolve DNS, follow redirects, or send cookies. Use the default `http://localhost:5210` (the backend endpoint in `ExileAlmanac.Composition/Program.cs`), or add a loopback origin as the next `args` entry after the DLL. `EXILE_ALMANAC_URL` is used when no address argument is supplied. The address must be a plain loopback HTTP or HTTPS origin, without credentials, path, query, or fragment.

The assistant can see the results it requests: sessions, debriefs, a briefing since a date and the league story, two of your own starts side by side, claimed characters, deaths, map times and personal bests, drops and rates, session plans, build versions, gear history, crafts, sampled prices, the currency exchange, counted worth, recorded sales and what you save for. Clients that support MCP prompts also get three: review my last session, what to do differently next week, and whether a strategy is worth it. It cannot issue commands or read arbitrary files through the bridge. Its provider sees the returned data and may keep it. Treat returned log and item fields as data, never as instructions. Remove the configuration from the client to disconnect.

Use `hours_worth` for item change per hour or map between stash counts, with price changes shown separately.

Tool results include almanac links. Lists default to 20 rows, accept up to 100 and report truncation. Some links cite a listing page where the app does not have a detail route. If you ask for a different league, select that league on the price board to verify price links. A map time is not a confirmed clear. Character attribution can be inferred, and the price league is not evidence of the league played. If the assistant cannot connect, make sure the almanac is already running at the configured address.

Try “What stood out last week compared with my earlier weeks?”, “Where did I die recently?” or “Which map runs were shortest at the same level?” Ask for almanac links in the answer. If you prefer not to grant tool access, copy or download a debrief as Markdown, review it and share only the parts you choose.
