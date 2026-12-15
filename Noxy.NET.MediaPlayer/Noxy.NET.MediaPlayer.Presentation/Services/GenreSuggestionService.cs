using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class GenreSuggestionService(IApiClient clientApi, IMetadataActionService serviceMetadataAction) : IGenreSuggestionService
{
    public async Task<ResponseGenreSuggestionStatus> GetStatus()
    {
        return await clientApi.GetGenreSuggestionStatus();
    }

    public async Task SetEnabled(bool isEnabled)
    {
        await clientApi.SetGenreSuggestions(isEnabled);
    }

    public async Task<List<string>> GetList(SongEdit edit, List<MetadataItem> genreList)
    {
        List<string> suggestionList = await clientApi.GetGenreSuggestionList(edit.Song.ID);
        HashSet<Guid> chosenSet = [.. edit.Model(MetadataKindEnum.Genre).ChosenIDList()];
        HashSet<string> chosenNameSet = [with(StringComparer.OrdinalIgnoreCase), .. genreList.Where(x => chosenSet.Contains(x.ID)).Select(x => x.Name)];

        return [.. suggestionList.Distinct(StringComparer.OrdinalIgnoreCase).Where(x => !chosenNameSet.Contains(x))];
    }

    public async Task Add(SongEdit edit, List<string> nameList, List<MetadataItem> genreList)
    {
        MetadataSetModel model = edit.Model(MetadataKindEnum.Genre).Clone();

        foreach (string name in nameList.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            Guid id = genreList.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))?.ID
                      ?? await serviceMetadataAction.Create(MetadataKindEnum.Genre, name, null);
            if (model.StateOf(id) != MetadataCheckStateEnum.Checked) model.Toggle(id);
        }

        edit.SetModel(MetadataKindEnum.Genre, model);
    }
}
