using System.Text.RegularExpressions;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Razor takes the value of a text parameter as it is written: Tab="Tab" passes the word "Tab", not what the member Tab holds. The compiler says nothing.
public partial class LiteralParameterRuleTest
{
    [GeneratedRegex(@"\[Parameter[^\]]*\](?:\s*\[[^\]]*\])*\s*public\s+string\??\s+(?<name>\w+)")]
    private static partial Regex TextParameter();

    [GeneratedRegex(@"\b(?:private|public|protected|internal)[^;=\n({]*?\bstring\??\s+(?<name>\w+)\s*(?:=>|\{|=|;)")]
    private static partial Regex TextMember();

    [GeneratedRegex(@"<(?<component>[A-Z]\w*)\b(?<attributes>(?:[^>""]|""[^""]*"")*)>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s(?<name>[A-Z]\w*)=""(?<value>[A-Za-z_]\w*)""")]
    private static partial Regex BareAttribute();

    [Theory]
    [InlineData("Noxy.NET.PoE2ItemFilter", "Noxy.NET.PoE2ItemFilter.WindowsApp")]
    [InlineData("Noxy.NET.IdleGame", "Noxy.NET.IdleGame.WindowsApp")]
    [InlineData("Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.WindowsApp")]
    [InlineData("Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.AndroidApp")]
    public void NoTextParameter_IsGivenTheNameOfAMember(string product, string project)
    {
        Dictionary<string, string> fileList = MarkupFileFixture.RazorPathList(product, project).ToDictionary(x => x, File.ReadAllText);
        ILookup<string, string> parameterList = fileList
            .SelectMany(file => TextParameter().Matches(file.Value).Select(match => (Component: Path.GetFileNameWithoutExtension(file.Key), Name: match.Groups["name"].Value)))
            .ToLookup(x => x.Component, x => x.Name);

        List<string> violationList = [.. fileList.SelectMany(file => ViolationList(file.Value, parameterList).Select(violation => $"{Path.GetFileName(file.Key)} {violation}"))];

        Assert.True(violationList.Count == 0, string.Join(Environment.NewLine, violationList));
    }

    // Each attribute of a text parameter whose value is the name of a text member of the same file: it needs an @.
    private static IEnumerable<string> ViolationList(string content, ILookup<string, string> parameterList)
    {
        HashSet<string> memberList = [.. TextMember().Matches(content).Select(x => x.Groups["name"].Value)];

        return Tag().Matches(content).SelectMany(tag => BareAttribute().Matches(tag.Groups["attributes"].Value)
            .Where(x => parameterList[tag.Groups["component"].Value].Contains(x.Groups["name"].Value) && memberList.Contains(x.Groups["value"].Value))
            .Select(x => $"<{tag.Groups["component"].Value} {x.Value.Trim()}>"));
    }
}
