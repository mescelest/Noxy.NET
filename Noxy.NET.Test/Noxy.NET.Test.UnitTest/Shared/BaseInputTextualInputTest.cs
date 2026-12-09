using Microsoft.AspNetCore.Components;
using Noxy.NET.Shared.UI.Components.Abstractions;
using Noxy.NET.Shared.UI.Models.Forms;

namespace Noxy.NET.Test.Shared;

// A text field says that it is being edited while the user types, before the value is committed (on leaving the field), so a page can offer save and discard at once. Typing writes nothing to the model.
public class BaseInputTextualInputTest
{
    private sealed class TitleModel
    {
        public string Title { get; set; } = "Original";
    }

    // The parameters are set from inside the component, the way the renderer would, because there is no renderer in this test.
    private sealed class TextInput : BaseInputTextual<string>
    {
        public void Bind(WebFormContext<TitleModel> context)
        {
            Name = nameof(TitleModel.Title);
            Context = context;
            Value = context.Model.Title;
            ValueChanged = EventCallback.Factory.Create<string?>(context, value => context.Model.Title = value ?? string.Empty);
        }

        public void Type(string text) => OnValueInput(new() { Value = text });
        public void Leave(string text) => OnValueChange(new() { Value = text });

        protected override string GetParsedValue(string value) => value;
    }

    private static TextInput BindTo(WebFormContext<TitleModel> context)
    {
        TextInput input = new();
        input.Bind(context);

        return input;
    }

    [Fact]
    public void Type_TextThatDiffersFromTheValue_TheFormHasPendingInput()
    {
        WebFormContext<TitleModel> context = new(new());
        TextInput input = BindTo(context);

        input.Type("Orig");

        Assert.True(context.HasPendingInput);
    }

    [Fact]
    public void Type_TextThatDiffersFromTheValue_TheFormRaisesChanged()
    {
        WebFormContext<TitleModel> context = new(new());
        int raised = 0;
        context.Changed += _ => raised++;
        TextInput input = BindTo(context);

        input.Type("Orig");

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Type_MoreOfTheSameDifference_TheFormRaisesChangedOnlyOnce()
    {
        WebFormContext<TitleModel> context = new(new());
        int raised = 0;
        context.Changed += _ => raised++;
        TextInput input = BindTo(context);

        input.Type("Orig");
        input.Type("Origi");

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Type_TextThatDiffersFromTheValue_TheModelIsNotWritten()
    {
        WebFormContext<TitleModel> context = new(new());
        TextInput input = BindTo(context);

        input.Type("Orig");

        Assert.Equal("Original", context.Model.Title);
    }

    [Fact]
    public void Type_TheTextOfTheValueAgain_TheFormHasNoPendingInput()
    {
        WebFormContext<TitleModel> context = new(new());
        TextInput input = BindTo(context);

        input.Type("Orig");
        input.Type("Original");

        Assert.False(context.HasPendingInput);
    }

    [Fact]
    public void Leave_AfterTyping_TheValueIsCommittedAndTheInputIsNoLongerPending()
    {
        WebFormContext<TitleModel> context = new(new());
        TextInput input = BindTo(context);

        input.Type("Edited");
        input.Leave("Edited");

        Assert.Equal("Edited", context.Model.Title);
        Assert.False(context.HasPendingInput);
        Assert.True(context.HasChanged);
    }

    [Fact]
    public void Type_InTwoFields_ThePendingInputEndsWhenBothAreDone()
    {
        WebFormContext<TitleModel> context = new(new());
        TextInput input = BindTo(context);
        context.SetFieldPending("Other", true);

        input.Type("Orig");
        input.Type("Original");

        Assert.True(context.HasPendingInput);
        context.SetFieldPending("Other", false);
        Assert.False(context.HasPendingInput);
    }
}
