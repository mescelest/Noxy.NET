using System.Globalization;
using Microsoft.AspNetCore.Components;
using Noxy.NET.Interfaces;
using Noxy.NET.UI.Interfaces;

namespace Noxy.NET.UI.Components.Abstractions;

public abstract class BaseInputTextual<TValue> : BaseInput<TValue>, IBaseInputTextual, INotifyInputChanged
{
    [Inject]
    protected IDebouncerService DebouncerService { get; set; } = null!;

    [Parameter]
    public int? Size { get; set; }
    protected int SizeCurrent => Size ?? 40;

    [Parameter]
    public int? OnInputDelay { get; set; }

    [Parameter]
    public EventCallback<ChangeEventArgs> OnChange { get; set; }

    protected string ValueInternal { get; set; } = string.Empty;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // A field that reports as it is typed in keeps what is typed while that still means its value: a minus sign on its way to a number is not wiped.
        if (!OnInputDelay.HasValue || !EqualityComparer<TValue>.Default.Equals(GetParsedValue(ValueInternal), Value)) ValueInternal = GetCurrentValue();
    }

    protected virtual string GetCurrentValue()
    {
        return Value switch
        {
            null => string.Empty,
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => Value.ToString() ?? string.Empty
        };
    }

    protected virtual void OnValueInput(ChangeEventArgs args)
    {
        string value = GetChangeEventArgsValue(args);

        // The value is written when the user leaves the field; until then the form is told that the text differs from it, which writes nothing to the model.
        SetPending(value != GetCurrentValue());

        if (!OnInputDelay.HasValue) return;

        if (OnInputDelay.Value > 0)
        {
            DebouncerService.Debounce(() => HandleChange(value), new(OnInputDelay.Value, true, UUIDString));
        }
        else
        {
            HandleChange(value);
        }
    }

    protected virtual void OnValueChange(ChangeEventArgs args)
    {
        OnChange.InvokeAsync(args);
        HandleChange(GetChangeEventArgsValue(args));
    }

    protected virtual void HandleChange(string value)
    {
        ValueInternal = value;
        NotifyChange(GetParsedValue(value));
    }

    protected abstract TValue? GetParsedValue(string value);

    private static string GetChangeEventArgsValue(ChangeEventArgs args)
    {
        return args.Value?.ToString() ?? string.Empty;
    }
}
