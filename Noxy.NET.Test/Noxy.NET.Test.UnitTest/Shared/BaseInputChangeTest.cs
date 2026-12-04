using Microsoft.AspNetCore.Components;
using Noxy.NET.UI.Components.Abstractions;
using Noxy.NET.UI.Models.Forms;

namespace Noxy.NET.Test.Shared;

// An input tells its form that a field changed. With @bind-Value the model is written by ValueChanged, so the form has to be told after that, or it compares the old value with the original and hears of nothing.
public class BaseInputChangeTest
{
    private sealed class NameModel
    {
        public string Title { get; set; } = "Original";
    }

    private sealed class CommitInput : BaseInput<string>
    {
        public void Commit(string value) => NotifyChange(value);
    }

    private static CommitInput BindTo(WebFormContext<NameModel> context)
    {
        CommitInput input = new()
        {
            Name = nameof(NameModel.Title),
            Context = context
        };
        input.ValueChanged = EventCallback.Factory.Create<string?>(context, value => context.Model.Title = value ?? string.Empty);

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
