using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Noxy.NET.Shared.UI.Components.ContextMenu;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Test.Shared;

// The text of an item is inside the button that has the tooltip of a disabled item, and a text has a tooltip of its own: over the text the reason is what has to show, as it does over the rest of the button.
public class ContextMenuEntryLabelRenderTest
{
    private static async Task<string> Render(ContextMenuItem item)
    {
        await using ServiceProvider services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<ContextMenuEntryLabel>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(ContextMenuEntryLabel.Item)] = item }));
            return root.ToHtmlString();
        });
    }

    [Fact]
    public async Task EnabledItem_TheTextIsItsOwnTooltip()
    {
        string html = await Render(ContextMenuItem.Item("Remove access", () => Task.CompletedTask));

        Assert.Contains("title=\"Remove access\"", html);
    }

    [Fact]
    public async Task DisabledItemWithAReason_TheTextHasTheReasonAsItsTooltip()
    {
        string html = await Render(ContextMenuItem.Item("Remove access", () => Task.CompletedTask, isDisabled: true, disabledReason: "You cannot remove your own account."));

        Assert.Contains("title=\"You cannot remove your own account.\"", html);
        Assert.DoesNotContain("title=\"Remove access\"", html);
    }

    [Fact]
    public async Task DisabledItemWithNoReason_TheTextIsItsOwnTooltip()
    {
        string html = await Render(ContextMenuItem.Item("Remove access", () => Task.CompletedTask, isDisabled: true));

        Assert.Contains("title=\"Remove access\"", html);
    }

    [Fact]
    public async Task ItemThatAsksTwice_DisabledWithAReason_BothTextsHaveTheReason()
    {
        string html = await Render(ContextMenuItem.Item("Delete account", () => Task.CompletedTask, isDisabled: true, disabledReason: "Nope.", confirmText: "Sure?"));

        Assert.DoesNotContain("title=\"Delete account\"", html);
        Assert.DoesNotContain("title=\"Sure?\"", html);
        Assert.Equal(2, html.Split("title=\"Nope.\"").Length - 1);
    }
}
