using System.Text.RegularExpressions;

namespace Noxy.NET.Test.MediaPlayer.Fixtures;

public static partial class ParameterFileFixture
{
    // Every component and base class source the parameter convention applies to.
    public static List<string> SourcePathList()
    {
        string root = StyleFileFixture.RepositoryRoot();
        char separator = Path.DirectorySeparatorChar;

        return new[] { "Noxy.NET.Shared.UI", "Noxy.NET.Shared.UI.Fluxor", "Noxy.NET.MediaPlayer" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, FolderOf(folder)), "*.*", SearchOption.AllDirectories))
            .Where(x => x.EndsWith(".razor", StringComparison.Ordinal) || x.EndsWith(".cs", StringComparison.Ordinal))
            .Where(x => !x.Contains($"{separator}bin{separator}") && !x.Contains($"{separator}obj{separator}") && !x.Contains($"{separator}lib{separator}"))
            .Order()
            .ToList();
    }

    // The shared libraries live in the Shared folder; the apps are in a folder of their own name.
    private static string FolderOf(string project) => project.StartsWith("Noxy.NET.Shared", StringComparison.Ordinal) ? Path.Combine("Shared", project) : project;

    // An optional parameter whose type is a non-nullable value type. Every enum in the repo is named "...Enum", so the name suffix is enough to recognise one.
    public static List<string> OptionalValueTypeList(string source)
    {
        return OptionalParameterList(source, ValueTypeRegex(), requireInitializer: false);
    }

    // An optional parameter that is a collection with an initializer; the pattern is a "field ??=" getter with AllowNull.
    public static List<string> OptionalCollectionList(string source)
    {
        return OptionalParameterList(source, CollectionTypeRegex(), requireInitializer: true);
    }

    // A parameter declared with the C# "required" keyword. Razor builds a component through the render tree, so "required" is never checked at a call site; [EditorRequired] is what warns there.
    public static List<string> RequiredKeywordList(string source)
    {
        return RequiredKeywordRegex().Matches(source).Select(x => x.Groups["name"].Value).ToList();
    }

    private static List<string> OptionalParameterList(string source, Regex typeRegex, bool requireInitializer)
    {
        List<string> violationList = [];
        foreach (Match match in ParameterRegex().Matches(source))
        {
            if (match.Groups["required"].Success || match.Groups["attributes"].Value.Contains("EditorRequired", StringComparison.Ordinal)) continue;
            if (!typeRegex.IsMatch(match.Groups["type"].Value)) continue;

            string name = match.Groups["name"].Value;
            if (requireInitializer && !match.Groups["initializer"].Success) continue;
            if (source.Contains($"EventCallback<{match.Groups["type"].Value}> {name}Changed", StringComparison.Ordinal)) continue;

            // A route parameter ("@page "/album/{Id:guid}"") is filled by the router and cannot be nullable unless the route says so.
            if (RouteParameterRegex().Matches(source).Any(route => route.Groups[1].Value == name)) continue;

            violationList.Add(name);
        }

        return violationList;
    }

    [GeneratedRegex(@"\[Parameter(?<attributes>[^\]]*)\](?:\s*\[[^\]]*\])*\s*public\s+(?<required>required\s+)?(?<type>[\w<>,.? ()]+?)\s+(?<name>\w+)\s*\{(?<body>[^{}]*)\}(?<initializer>\s*=)?")]
    private static partial Regex ParameterRegex();

    [GeneratedRegex(@"\[(?:Cascading)?Parameter[^\]]*\](?:\s*\[[^\]]*\])*\s*public\s+required\s+[\w<>,.? ()]+?\s+(?<name>\w+)\s*\{")]
    private static partial Regex RequiredKeywordRegex();

    [GeneratedRegex(@"^@page\s+""[^""]*\{(\w+)(?::\w+)?\}", RegexOptions.Multiline)]
    private static partial Regex RouteParameterRegex();

    [GeneratedRegex(@"^(?:bool|int|long|double|float|decimal|TimeSpan|Guid|DateTime|\w+Enum)$")]
    private static partial Regex ValueTypeRegex();

    [GeneratedRegex(@"^(?:List|IReadOnlyList|IReadOnlySet|HashSet|Dictionary|IReadOnlyDictionary)<.*>$")]
    private static partial Regex CollectionTypeRegex();
}
