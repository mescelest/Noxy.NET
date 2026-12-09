using Microsoft.AspNetCore.Components;
using Noxy.NET.Shared.UI.Components.Abstractions;
using Noxy.NET.Shared.UI.Models.Forms;

namespace Noxy.NET.Test.Shared;

// An input tells its form that a field changed. With @bind-Value the model is written by ValueChanged, so the form has to be told after that, or it compares the old value with the original and hears of nothing.
public class BaseInputChangeTest
{
    private sealed class NameModel
    {
        public string Title { get; set; } = "Original";
    }

    // The parameters are set from inside the component, the way the renderer would, because there is no renderer in this test.
    private sealed class CommitInput : BaseInput<string>
    {
        public void Bind(WebFormContext<NameModel> context)
        {
            Context = context;
            Name = nameof(NameModel.Title);
            ValueChanged = EventCallback.Factory.Create<string?>(context, value => context.Model.Title = value ?? string.Empty);
        }

        public void Commit(string value) => NotifyChange(value);
    }

    private static CommitInput BindTo(WebFormContext<NameModel> context)
    {
        CommitInput input = new();
        input.Bind(context);

        return input;
    }

    [Fact]
    public void Commit_OnTheFirstEdit_TheFormHasChanged()
    {
        WebFormContext<NameModel> context = new(new());
        CommitInput input = BindTo(context);

        input.Commit("Edited");

        Assert.True(context.HasChanged);
    }

    [Fact]
    public void Commit_OnTheFirstEdit_TheFormRaisesChanged()
    {
        WebFormContext<NameModel> context = new(new());
        int raised = 0;
        context.Changed += _ => raised++;
        CommitInput input = BindTo(context);

        input.Commit("Edited");

        Assert.True(raised > 0);
    }
}
