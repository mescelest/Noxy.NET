using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a device that comes online does about the sessions that are running, by the account's join mode.
public static class SessionJoinChoice
{
    // The sessions a device can join: those with a device that makes the sound, other than the one the device is in.
    public static List<ResponseSession> CandidateList(List<ResponseSession> sessionList, Guid deviceID)
    {
        return [.. sessionList.Where(x => x.MemberList.Any(y => y.IsActive) && x.MemberList.All(y => y.DeviceID != deviceID))];
    }

    public static SessionJoinDecisionEnum Decide(SessionJoinModeEnum mode, int candidateCount)
    {
        switch (mode)
        {
            case SessionJoinModeEnum.Own:
                return SessionJoinDecisionEnum.Stay;
            case SessionJoinModeEnum.Join:
                return candidateCount switch
                {
                    0 => SessionJoinDecisionEnum.Stay,
                    1 => SessionJoinDecisionEnum.JoinOne,
                    _ => SessionJoinDecisionEnum.Prompt
                };
            case SessionJoinModeEnum.Ask:
                return candidateCount == 0 ? SessionJoinDecisionEnum.Stay : SessionJoinDecisionEnum.Prompt;
            default:
                throw new InvalidEnumArgumentException(nameof(mode), (int)mode, typeof(SessionJoinModeEnum));
        }
    }
}
