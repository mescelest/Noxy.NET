using Microsoft.JSInterop;
using Noxy.NET.MediaPlayer.AndroidApp.Components.Home;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.Shared.UI.Extensions;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Keeps the pictures as blobs of the web view, through the script next to AlbumArt (the same as the Windows app has). It lives as long as the page: the blobs go with the page, so a page that is gone leaves nothing to let go of.
public class JsBlobUriStore(IJSRuntime runtime) : IBlobUriStore
{
    private const string FunctionCreate = "Create";
    private const string FunctionRevoke = "Revoke";

    private IJSObjectReference? _module;

    public async Task<string> Create(string dataUri)
    {
        IJSObjectReference module = await GetModule();

        return await module.InvokeAsync<string>(FunctionCreate, dataUri);
    }

    public async Task Revoke(string blobUri)
    {
        try
        {
            IJSObjectReference module = await GetModule();
            await module.InvokeVoidAsync(FunctionRevoke, blobUri);
        }
        catch (JSDisconnectedException) { }
        catch (JSException) { }
    }

    private async Task<IJSObjectReference> GetModule()
    {
        return _module ??= await runtime.InvokeAsync<IJSObjectReference>("import", runtime.GetComponentPath(typeof(AlbumArt), local: true));
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException) { }
        catch (JSException) { }

        _module = null;
    }
}
