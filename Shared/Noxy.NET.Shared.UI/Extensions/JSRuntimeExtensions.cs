using System.Reflection;
using Microsoft.JSInterop;

namespace Noxy.NET.Shared.UI.Extensions;

public static class JSRuntimeExtensions
{
    // The key of the assembly metadata that holds the root namespace of an assembly whose name is not its root namespace (an app that ships as NoxyPlayer.exe in the namespace Noxy.NET.MediaPlayer.WindowsApp). The project file sets it:
    // <AssemblyAttribute Include="System.Reflection.AssemblyMetadataAttribute"><_Parameter1>RootNamespace</_Parameter1><_Parameter2>$(RootNamespace)</_Parameter2></AssemblyAttribute>
    public const string RootNamespaceMetadataKey = "RootNamespace";

    public static string GetComponentPath(this IJSRuntime self, Type componentType, bool local = false)
    {
        string? nameComponent = componentType.FullName;
        ArgumentException.ThrowIfNullOrWhiteSpace(nameComponent);

        Assembly assembly = Assembly.GetCallingAssembly();
        string? nameAssembly = assembly.GetName().Name;
        ArgumentException.ThrowIfNullOrWhiteSpace(nameAssembly);

        // Without the metadata the root namespace is taken to be the name of the assembly, as it is for every library.
        string nameRoot = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(x => x.Key == RootNamespaceMetadataKey)?.Value ?? nameAssembly;

        return BuildComponentPath(nameComponent, nameAssembly, nameRoot, local);
    }

    // The path of the script that belongs to a component: the folders of the component below the root namespace of its assembly. The assets of a library are served under the name of the assembly.
    public static string BuildComponentPath(string nameComponent, string nameAssembly, string nameRoot, bool local)
    {
        string nameParsed = ExtractUniqueSuffix(nameComponent, nameRoot);
        string nameClassPartial = nameParsed.Split('`').First();
        string path = nameClassPartial.Replace('.', '/');

        return local ? $"./{path}.razor.js" : $"./_content/{nameAssembly}/{path}.razor.js";
    }

    private static string ExtractUniqueSuffix(string target, string reference, char separator = '.')
    {
        string[] refParts = reference.Split(separator);
        string[] tgtParts = target.Split(separator);
        int commonLength = Math.Min(refParts.Length, tgtParts.Length);
        int i = 0;

        while (i < commonLength && refParts[i] == tgtParts[i]) i++;

        return i < tgtParts.Length ? string.Join(separator, tgtParts[i..]) : string.Empty;
    }
}
