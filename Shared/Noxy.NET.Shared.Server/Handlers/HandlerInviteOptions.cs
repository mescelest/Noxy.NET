using Mediator;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerInviteOptions(IOptionsMonitor<ConfigRegistration> configRegistration) : IQueryHandler<QueryInviteOptions, ResponseInviteOptions>
{
    public ValueTask<ResponseInviteOptions> Handle(QueryInviteOptions query, CancellationToken cancellationToken)
    {
        ConfigRegistration config = configRegistration.CurrentValue;
        return ValueTask.FromResult(new ResponseInviteOptions { ExpiryMinutesList = [.. config.InviteExpiryMinutesList], DefaultMinutes = config.InviteExpiryDefaultMinutes });
    }
}
