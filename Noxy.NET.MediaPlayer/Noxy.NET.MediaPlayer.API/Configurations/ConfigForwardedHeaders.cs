namespace Noxy.NET.MediaPlayer.API.Configurations;

public class ConfigForwardedHeaders
{
    public const string SectionName = "ForwardedHeaders";

    // The addresses of the reverse proxies in front of the API (nginx, Cloudflare's tunnel, a load balancer). Empty when the API is reached directly: the forwarded headers are then ignored, as any client could otherwise send them and pose as another address.
    public string[] KnownProxyList { get; set; } = [];
}
