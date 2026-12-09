using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Noxy.NET.Shared.UI.Components.InputElements;
using Noxy.NET.Test.Shared.Fakes;

namespace Noxy.NET.Test.Shared;

public class InputElementRangeRenderTest
{
    private static async Task<string> Render(Dictionary<string, object?> parameterMap)
    {
        await using ServiceProvider services = new ServiceCollection().AddLogging().AddSingleton<IJSRuntime, FakeJSRuntime>().BuildServiceProvider();
        await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<InputElementRange>(ParameterView.FromDictionary(parameterMap));
            return root.ToHtmlString();
        });
    }

    [Fact]
    public async Task WithoutShowValue_NoReadoutIsRendered()
    {
        string html = await Render(new() { [nameof(InputElementRange.Min)] = 0.0, [nameof(InputElementRange.Max)] = 100.0, [nameof(InputElementRange.Value)] = 40.0 });

        Assert.DoesNotContain("readout", html);
    }

    [Fact]
    public async Task WithShowValue_TheReadoutHoldsTheValue()
    {
        string html = await Render(new() { [nameof(InputElementRange.Min)] = 0.0, [nameof(InputElementRange.Max)] = 100.0, [nameof(InputElementRange.Value)] = 40.0, [nameof(InputElementRange.ShowValue)] = true });

        Assert.Contains("readout", html);
        Assert.Contains(">40</div>", html);
    }

    [Fact]
    public async Task WithValueFormat_TheReadoutIsWrittenByIt()
    {
        Func<double, string> format = value => $"{value - -23:0} of 13";
        string html = await Render(new()
        {
            [nameof(InputElementRange.Min)] = -23.0, [nameof(InputElementRange.Max)] = -10.0, [nameof(InputElementRange.Value)] = -18.0, [nameof(InputElementRange.ShowValue)] = true,
            [nameof(InputElementRange.ValueFormat)] = format
        });

        Assert.Contains(">5 of 13</div>", html);
    }
}
