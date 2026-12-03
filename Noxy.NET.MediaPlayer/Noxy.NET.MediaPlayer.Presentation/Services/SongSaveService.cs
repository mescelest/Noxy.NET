using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class SongSaveService(IMediaEditService serviceMediaEdit, IMetadataActionService serviceMetadataAction) : ISongSaveService
{
    public async Task<SongSaveResult> Save(SongEdit edit)
    {
        List<SongSavePartEnum> failedList = [];
        Exception? first = null;

        if (!edit.Form.IsSameAs(edit.Song)) await Run(SongSavePartEnum.Fields, () => serviceMediaEdit.Edit(edit.Song, edit.Form));

        await SaveRelation(MetadataKindEnum.Artist, SongSavePartEnum.Artist);
        await SaveRelation(MetadataKindEnum.Album, SongSavePartEnum.Album);
        await SaveRelation(MetadataKindEnum.Genre, SongSavePartEnum.Genre);

        return new(failedList, first);

        async Task SaveRelation(MetadataKindEnum kind, SongSavePartEnum part)
        {
            MetadataSetModel model = edit.Model(kind);
            if (model.HasChange) await Run(part, () => serviceMetadataAction.Apply(kind, model.GetChangeList()));
        }

        async Task Run(SongSavePartEnum part, Func<Task> call)
        {
            try
            {
                await call();
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException or OperationCanceledException)
            {
                failedList.Add(part);
                first ??= exception;
            }
        }
    }
}
