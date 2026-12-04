using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerInviteOptions(IOptionsMonitor<ConfigRegistration> configRegistration) : IQueryHandler<QueryInviteOptions, ResponseInviteOptions>
{
    public ValueTask<ResponseInviteOptions> Handle(QueryInviteOptions query, CancellationToken cancellationToken)
    {
        ConfigRegistration config = configRegistration.CurrentValue;
        return ValueTask.FromResult(new ResponseInviteOptions { ExpiryMinutesList = [.. config.InviteExpiryMinutesList], DefaultMinutes = config.InviteExpiryDefaultMinutes });
    }
}
