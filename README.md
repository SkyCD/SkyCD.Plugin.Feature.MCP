# SkyCD MCP server

This plugin exposes SkyCD catalog tools to Model Context Protocol clients over a loopback HTTP endpoint. Enable the plugin in SkyCD, then open its page in **Options → Artificial Intelligence → MCP Server** to set the port and select exposed tools.

The default endpoint is `http://127.0.0.1:8765/mcp`. The plugin uses SkyCD's SDK to discover and invoke catalog commands.
