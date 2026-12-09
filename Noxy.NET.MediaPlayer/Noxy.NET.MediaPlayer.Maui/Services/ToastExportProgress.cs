using Noxy.NET.MediaPlayer.Maui.Resources;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.Shared.UI.Enums;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.MediaPlayer.Maui.Services;

// Shows an export of several items as a pinned toast with a bar and a button that stops it.
public partial class ToastExportProgress(IToastService serviceToast) : IExportProgress
{
    public IExportProgressSession Begin(int total)
    {
        return new Session(serviceToast, total);
    }

    // ReSharper disable once PartialTypeWithSinglePart
    private sealed partial class Session : IExportProgressSession
    {
        private readonly IToastService _serviceToast;
        private readonly CancellationTokenSource _source = new();
        private readonly Toast _toast;
        private readonly int _total;

        public Session(IToastService serviceToast, int total)
        {
            _serviceToast = serviceToast;
            _total = total;
            _toast = serviceToast.ShowProgress(Text(0), 0, StatusEnum.Highlight, Stop, MauiTexts.ExportStop);
        }

        public CancellationToken Token => _source.Token;

        public void Report(int done)
        {
            _serviceToast.Update(_toast.ID, Text(done), _total == 0 ? 1 : (double)done / _total);
        }

        public void Dispose()
        {
            _serviceToast.Dismiss(_toast.ID);
            _source.Dispose();
        }

        // The button of the toast: the export notices at the next item.
        private void Stop()
        {
            try
            {
                _source.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // The export ended while the button was pressed.
            }
        }

        private string Text(int done) => string.Format(MauiTexts.ExportProgress, done, _total);
    }
}
