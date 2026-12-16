using System.Text.Json.Nodes;
using SkyCD.Plugin.Feature.MCP.Configuration;
using SkyCD.SDK.Capabilities.Cli;
using Xunit;

namespace SkyCD.Plugin.Feature.MCP.Tests;

public sealed class McpOptionsDraftTests
{
    [Fact]
    public void Save_PreservesAnExplicitSelectionAndUnavailableTools()
    {
        var draft = CreateDraft(["skycd.open", "skycd.unavailable"]);

        Assert.Equal("[\"skycd.open\",\"skycd.unavailable\"]", draft.Save().Settings["exposed_tools"]);
        draft.SetAll(false);
        Assert.Equal("[]", draft.Save().Settings["exposed_tools"]);
        draft.SetAll(true);
        Assert.Null(draft.Save().Settings["exposed_tools"]);
    }

    [Fact]
    public void Search_ChecksCommandNamesAndDescriptions()
    {
        var draft = CreateDraft(null);
        draft.Search = "catalog";
        Assert.Equal("skycd.open", Assert.Single(draft.VisibleTools).Name);
        draft.Search = "missing";
        Assert.Empty(draft.VisibleTools);
    }

    [Fact]
    public void Save_RejectsInvalidPortsWithoutChangingPersistedSettings()
    {
        var draft = CreateDraft(null);
        draft.Port = 0;
        Assert.False(draft.Save().Success);
        draft.Port = 9100;
        draft.Enabled = false;
        draft.ShowStatusIcon = false;
        var saved = draft.Save();
        Assert.True(saved.Success);
        Assert.Equal("9100", saved.Settings["port"]);
        Assert.Equal("False", saved.Settings["enabled"]);
        Assert.Equal("False", saved.Settings["show_status_icon"]);
    }

    private static McpOptionsDraft CreateDraft(string[]? exposed) =>
        new(new McpSettings(true, 8765, exposed),
            [new CliCommandDescriptor("open", "Open a catalog.", new JsonObject(), new JsonObject())],
            null, key => key);
}
