[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Feature.MCP?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Feature.MCP?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.MCP/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Feature.MCP/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.MCP/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Feature.MCP/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.MCP/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# MCP Server

AI assistant apps cannot see your SkyCD catalog on their own. MCP Server builds a small bridge so they can. The bridge speaks MCP (Model Context Protocol), the standard way AI apps ask programs on your computer to do things. You approve which SkyCD commands an assistant may use, and the bridge only listens on your own computer (`127.0.0.1`), so catalog data never leaves your machine. Once it is running, a connected assistant can list your file formats, open one of your catalogs, or convert it. Those are the same jobs the SkyCD command line can do, but through conversation instead of typed commands.

![SkyCD Options dialog with the MCP Server page open](.github/images/SkyCD.Plugin.Feature.MCP-options.png)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "MCP Server" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Feature.MCP.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Feature.MCP/releases).
2. A `.nupkg` file is a ZIP archive. Extract it and copy everything from its `lib/net10.0` folder into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). Keep `SkyCD.Plugin.Feature.MCP.dll`, its `.deps.json` and the bundled `ModelContextProtocol*.dll` files together in that folder; the server needs them.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The same package is published to the SkyCD marketplace feed and the SkyCD GitHub Packages feed; the releases page lists every version.

## Usage

1. Enable the plugin, then open **Options → Artificial Intelligence (AI) → MCP Server**.
2. Leave **Enable MCP server** on and keep the port at its default `8765`, or type a free port between 1 and 65535. Press **Save**.
3. The page now shows **Server URL** `http://127.0.0.1:8765/mcp` with a **Copy URL** button, and an MCP icon appears in the SkyCD status bar. Hover it for "MCP server is running at http://127.0.0.1:8765/mcp", or "MCP server is stopped." when the server is off.
4. Open **Options → Artificial Intelligence (AI) → MCP Tools**. The grid lists every command that can be offered to an assistant, with its name and description; type in the search box to narrow it down, tick the ones you want to offer, and use the two icon buttons to select or clear everything at once. The line above the grid counts your choices, for example "6 of 14 tools exposed". Press **Save**.
5. In your AI assistant's MCP settings, point it at the copied URL, `http://127.0.0.1:8765/mcp`. Each exposed command arrives as a tool named after the command: `skycd.fileformats.list`, `skycd.open`, `skycd.convert`, and so on.

Changing the port or the tool selection restarts the server, because the list of tools is fixed when it starts. For a quick manual check you can also open `http://127.0.0.1:8765/mcp/tools` in a browser to see the tools that are currently exposed.

## Configuration

Both pages live under **Options → Artificial Intelligence (AI)**.

**MCP Server**

- **Enable MCP server**: on by default. Turns the server off without uninstalling the plugin; the status icon then reports the server as stopped.
- **Show MCP status icon**: on by default. Shows or hides the MCP icon in the status bar.
- **Port**: 1 to 65535, default `8765`. Change it when another program already uses the port. Saving an out-of-range value reports "Enter a port from 1 to 65535."
- **Server URL** with **Copy URL**: visible only while the server runs, so you can paste the address into your AI app.

**MCP Tools**

- **Search tools**: filters the list by command name or description.
- Selection summary: how many of the available commands are exposed. Saving with every command ticked keeps future commands exposed too; unticking any command freezes the list to exactly the ones you ticked.
- **Name** and **Description** columns: the tool name your AI app will see, and what the command does.

## License

[BSD-2-Clause](LICENSE). Bundled dependencies retain their own licenses:

- [ModelContextProtocol.AspNetCore](third-party-licenses/ModelContextProtocol.AspNetCore) (Apache-2.0)

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Feature.MCP/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout); restore requires access to the SkyCD GitHub Packages feed.
- Build and test: `dotnet build SkyCD.Plugin.Feature.MCP.slnx -c Release` and `dotnet test SkyCD.Plugin.Feature.MCP.slnx -c Release --no-build`.

The plugin is released under the BSD 2-Clause License; see [LICENSE](LICENSE).