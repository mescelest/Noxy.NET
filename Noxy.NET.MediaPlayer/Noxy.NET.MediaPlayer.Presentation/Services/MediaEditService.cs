using Noxy.NET.MediaPlayer.Application.Requests.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class MediaEditService(IApiClient clientApi, ISyncService serviceSync) : IMediaEditService
{
    // The artists, the album and the genres are not part of it: they are written through the metadata action service.
    public async Task Edit(ResponseMediaFile original, FormModelEditMedia model)
    {
        RequestUpdateMedia request = new();
        bool changed = false;

        if (FormModelEditMedia.Differs(original.Title, model.Title))
        {
            request.Title = new(FormModelEditMedia.Normalize(model.Title));
            changed = true;
        }

        if (FormModelEditMedia.Differs(original.Subtitle, model.Subtitle))
        {
            request.Subtitle = new(FormModelEditMedia.Normalize(model.Subtitle));
            changed = true;
        }

        if (FormModelEditMedia.Differs(original.Comment, model.Comment))
        {
            request.Comment = new(FormModelEditMedia.Normalize(model.Comment));
            changed = true;
        }

        if (original.TrackNumber != model.TrackNumber)
        {
            request.TrackNumber = new(model.TrackNumber);
            changed = true;
        }

        if (original.DiscNumber != model.DiscNumber)
        {
            request.DiscNumber = new(model.DiscNumber);
            changed = true;
        }

        if (original.Year != model.Year)
        {
            request.Year = new(model.Year);
            changed = true;
        }

        if (!changed) return;

        ResponseMediaFile answer = await clientApi.UpdateMedia(original.ID, request);
        await serviceSync.ApplyMediaUpdated(answer);
    }
}
