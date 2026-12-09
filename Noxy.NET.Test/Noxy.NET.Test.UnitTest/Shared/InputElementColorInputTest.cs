using Microsoft.AspNetCore.Components;
using Noxy.NET.Shared.UI.Components.InputElements;
using Noxy.NET.Shared.UI.Models.Forms;

namespace Noxy.NET.Test.Shared;

// The browser sends input while the colour is dragged in the picker and change when the picker is closed: the form hears of the drag at once, and the value is written at the end.
public class InputElementColorInputTest
{
    private sealed class ColorModel
    {
        public string? Color { get; set; } = "#112233";
    }

    // The parameters are set from inside the component, the way the renderer would, because there is no renderer in this test.
    private sealed class ColorInput : InputElementColor
    {
        public void Bind(WebFormContext<ColorModel> context)
        {
            Name = nameof(ColorModel.Color);
            Context = context;
            Value = context.Model.Color;
            ValueChanged = EventCallback.Factory.Create<string?>(context, value => context.Model.Color = value);
        }

        public void Drag(string color) => OnColorInput(new() { Value = color });
        public void Close(string color) => OnInputChange(new() { Value = color });
    }

    private static ColorInput BindTo(WebFormContext<ColorModel> context)
    {
        ColorInput input = new();
        input.Bind(context);

        return input;
    }

    [Fact]
    public void Drag_ToAnotherColour_TheFormHasPendingInputAndTheModelIsNotWritten()
    {
        WebFormContext<ColorModel> context = new(new());
        ColorInput input = BindTo(context);

        input.Drag("#445566");

        Assert.True(context.HasPendingInput);
        Assert.Equal("#112233", context.Model.Color);
    }

    [Fact]
    public void Drag_BackToTheColourOfTheValue_TheFormHasNoPendingInput()
    {
        WebFormContext<ColorModel> context = new(new());
        ColorInput input = BindTo(context);

        input.Drag("#445566");
        input.Drag("#112233");

        Assert.False(context.HasPendingInput);
    }

    [Fact]
    public void Close_AfterDragging_TheColourIsWrittenAndTheInputIsNoLongerPending()
    {
        WebFormContext<ColorModel> context = new(new());
        ColorInput input = BindTo(context);

        input.Drag("#445566");
        input.Close("#445566");

        Assert.Equal("#445566", context.Model.Color);
        Assert.False(context.HasPendingInput);
    }
}
