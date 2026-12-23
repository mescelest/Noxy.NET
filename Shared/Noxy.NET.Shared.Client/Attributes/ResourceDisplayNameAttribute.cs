using System.ComponentModel;
using System.Reflection;
using System.Resources;

namespace Noxy.NET.Shared.Client;

// The name of a form field, read from a resource class by the name of its text. It is a DisplayName, which is what a form looks for.
[AttributeUsage(AttributeTargets.Property)]
public class ResourceDisplayNameAttribute(Type resource, string key) : DisplayNameAttribute
{
    public override string DisplayName =>
        (resource.GetProperty(nameof(ResourceManager), BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as ResourceManager)?.GetString(key)
        ?? throw new InvalidOperationException($"There is no text named {key}.");
}
