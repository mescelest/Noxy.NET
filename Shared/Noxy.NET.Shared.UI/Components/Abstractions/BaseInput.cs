using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.Shared.UI.Components.Abstractions;

public abstract class BaseInput : BaseComponentElement, IBaseInput
{
    [CascadingParameter]
    public IWebFormContext? Context { get; set; }

    [Parameter]
    public string? ID { get; set; }
    protected string IDCurrent => ID ?? UUIDCode;

    [Parameter]
    public string? Name { get; set; }

    protected static string? GetFieldNameFromExpression<T>(Expression<Func<T>>? expression)
    {
        return expression?.Body switch
        {
            MemberExpression member => member.Member.Name,
            UnaryExpression { Operand: MemberExpression m } => m.Member.Name,
            _ => null
        };
    }
}

public abstract class BaseInput<TValue> : BaseInput, IBaseInput<TValue>
{
    [Parameter]
    public TValue? Value { get; set; }

    [Parameter]
    public EventCallback<TValue?> ValueChanged { get; set; }

    [Parameter]
    public Expression<Func<TValue?>>? ValueExpression { get; set; }

    // The model is written by ValueChanged (@bind-Value), and the form compares the model with the value the field started with, so the form is told after the value is written: told before, it sees the old value and hears of nothing until the next edit.
    protected void NotifyChange(TValue? value)
    {
        ValueChanged.InvokeAsync(value);
        Context?.NotifyFieldChanged(GetName());

        // What was typed or dragged is the value now.
        SetPending(false);
    }

    // The user is partway through changing the field and the value is not written yet.
    protected void SetPending(bool isPending)
    {
        Context?.SetFieldPending(GetName(), isPending);
    }

    protected string GetName()
    {
        return Name ?? GetFieldNameFromExpression(ValueExpression) ?? UUIDCode;
    }
}
