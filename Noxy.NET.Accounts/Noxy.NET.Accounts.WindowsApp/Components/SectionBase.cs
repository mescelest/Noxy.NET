using Microsoft.AspNetCore.Components;
using Noxy.NET.Accounts.Presentation.Services;
using Noxy.NET.Shared.Client;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.Accounts.WindowsApp.Components;

/// <summary>A screen over one tab's server: it loads, and after every change loads again, so it never shows a change the server did not take.</summary>
public abstract class SectionBase : ComponentBase
{
    [Inject]
    private IToastService ServiceToast { get; set; } = null!;

    [Parameter, EditorRequired]
    public AdminClient Client { get; set; } = null!;

    protected bool IsLoaded { get; private set; }
    protected bool HasFailed { get; private set; }

    protected abstract Task Load();

    protected override Task OnInitializedAsync() => Reload();

    protected async Task Reload()
    {
        try
        {
            HasFailed = false;
            await Load();
            IsLoaded = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            HasFailed = true;
            ServiceToast.ShowError(exception.ToActionMessage());
        }
    }

    protected async Task<bool> Run(Func<Task> action)
    {
        bool isDone = false;
        try
        {
            await action();
            isDone = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            ServiceToast.ShowError(exception.ToActionMessage());
        }

        await Reload();

        return isDone;
    }
}
