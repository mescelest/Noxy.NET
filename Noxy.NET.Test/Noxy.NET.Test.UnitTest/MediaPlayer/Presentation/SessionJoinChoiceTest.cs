using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SessionJoinChoiceTest
{
    private static readonly Guid ThisDeviceID = Guid.CreateVersion7();

    private static ResponseSession Session(bool hasActive, bool includesThisDevice = false)
    {
        Guid? activeID = hasActive ? Guid.CreateVersion7() : null;
        List<ResponseDevice> memberList =
        [
            .. (activeID is { } id ? [new ResponseDevice { DeviceID = id, Name = "Player", IsActive = true }] : Array.Empty<ResponseDevice>()),
            new() { DeviceID = includesThisDevice ? ThisDeviceID : Guid.CreateVersion7(), Name = "Other", IsActive = false }
        ];

        return new() { SessionID = Guid.CreateVersion7(), Title = null, Artist = null, AlbumID = null, IsPlaying = hasActive, MemberList = memberList };
    }

    [Theory]
    [InlineData(SessionJoinModeEnum.Own, 0, SessionJoinDecisionEnum.Stay)]
    [InlineData(SessionJoinModeEnum.Own, 1, SessionJoinDecisionEnum.Stay)]
    [InlineData(SessionJoinModeEnum.Own, 3, SessionJoinDecisionEnum.Stay)]
    [InlineData(SessionJoinModeEnum.Join, 0, SessionJoinDecisionEnum.Stay)]
    [InlineData(SessionJoinModeEnum.Join, 1, SessionJoinDecisionEnum.JoinOne)]
    [InlineData(SessionJoinModeEnum.Join, 2, SessionJoinDecisionEnum.Prompt)]
    [InlineData(SessionJoinModeEnum.Ask, 0, SessionJoinDecisionEnum.Stay)]
    [InlineData(SessionJoinModeEnum.Ask, 1, SessionJoinDecisionEnum.Prompt)]
    [InlineData(SessionJoinModeEnum.Ask, 2, SessionJoinDecisionEnum.Prompt)]
    public void Decide_FollowsTheModeAndTheNumberOfCandidates(SessionJoinModeEnum mode, int candidateCount, SessionJoinDecisionEnum expected)
    {
        Assert.Equal(expected, SessionJoinChoice.Decide(mode, candidateCount));
    }

    [Fact]
    public void CandidateList_LeavesOutSessionsWithoutAnActiveDevice_AndTheOneThisDeviceIsIn()
    {
        ResponseSession playing = Session(true);
        ResponseSession noPlayer = Session(false);
        ResponseSession own = Session(true, true);

        List<ResponseSession> candidateList = SessionJoinChoice.CandidateList([playing, noPlayer, own], ThisDeviceID);

        Assert.Equal([playing], candidateList);
    }

    [Fact]
    public void Decide_WithAnUnknownMode_Throws()
    {
        Assert.Throws<InvalidEnumArgumentException>(() => SessionJoinChoice.Decide((SessionJoinModeEnum)99, 1));
    }
}
