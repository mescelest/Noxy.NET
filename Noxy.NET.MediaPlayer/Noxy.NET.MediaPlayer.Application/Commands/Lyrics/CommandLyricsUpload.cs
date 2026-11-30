using Mediator;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Commands.Lyrics;

public record CommandLyricsUpload(Guid UserID, List<LyricsUploadFile> FileList, bool Replace = false) : ICommand<List<ResponseLyricsUpload>>;
