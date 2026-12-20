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

        Assert.Equal("[\"skycd.open\",\"skycd.unavailable\"]", draft.BuildSettings()!.Write()["exposed_tools"]);
        draft.SetAll(false);
        Assert.Equal("[]", draft.BuildSettings()!.Write()["exposed_tools"]);
        draft.SetAll(true);
        Assert.Null(draft.BuildSettings()!.Write()["exposed_tools"]);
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
        Assert.Null(draft.BuildSettings());
        draft.Port = 9100;
        draft.Enabled = false;
        draft.ShowStatusIcon = false;
        var saved = draft.BuildSettings();
        Assert.NotNull(saved);
        Assert.Equal("9100", saved.Write()["port"]);
        Assert.Equal("False", saved.Write()["enabled"]);
        Assert.Equal("False", saved.Write()["show_status_icon"]);
    }

    private static McpOptionsDraft CreateDraft(string[]? exposed) =>
        new(new McpSettings(true, 8765, exposed),
            [new CliCommandDescriptor("open", "Open a catalog.", new JsonObject(), new JsonObject())],
            null, key => key);
}
