using System.Text;
using System.Text.RegularExpressions;

namespace Noxy.NET.Deploy.Services;

// Reads what a pty shell prints, in chunks of any size: whole lines, sudo's password prompt (which has no newline), and the exit code that the command line ends with
// (echo <sentinel>$?). The echo of the typed command is dropped.
public partial class PtyOutputParser(string sentinel)
{
    private readonly StringBuilder _buffer = new();
    private bool _afterPrompt;

    [GeneratedRegex(@"\x1B\[[0-9;?]*[ -/]*[@-~]|\x1B\][^\x07]*\x07|\r")]
    private static partial Regex Escapes();

    [GeneratedRegex(@"(\[sudo\] password for [^:]*:|^Password:)\s*$")]
    private static partial Regex Prompt();

    [GeneratedRegex(@"^(Sorry, try again\.?|sudo: \d+ incorrect password attempts?)")]
    private static partial Regex Wrong();

    [GeneratedRegex(@"(?m)^NOXYREADY_\d+\n")]
    private static partial Regex Ready();

    // Whether the shell has printed the line that says it takes commands now: everything it printed so far is given.
    public static bool IsReady(string seen) => Ready().IsMatch(Clean(seen));

    public List<ParsedItem> Feed(string chunk)
    {
        List<ParsedItem> itemList = [];
        _buffer.Append(chunk);
        string text = _buffer.ToString();

        int start = 0;
        int newline;
        while ((newline = text.IndexOf('\n', start)) >= 0)
        {
            AddLine(Clean(text[start..newline]), itemList);
            start = newline + 1;
        }

        string rest = text[start..];
        _buffer.Clear();
        if (Prompt().IsMatch(Clean(rest)))
        {
            itemList.Add(new(ParsedKindEnum.SudoPrompt, ""));
            _afterPrompt = true;
        }
        else
        {
            _buffer.Append(rest);
        }

        return itemList;
    }

    private static string Clean(string text) => Escapes().Replace(text, "");

    private void AddLine(string line, List<ParsedItem> itemList)
    {
        bool afterPrompt = _afterPrompt;
        _afterPrompt = false;

        // The typed command comes back from the pty: it holds the sentinel followed by $?, never by a number.
        if (line.Contains(sentinel + "$?", StringComparison.Ordinal)) return;
        // The line sudo ends the prompt with, once the password is in.
        if (afterPrompt && line.Length == 0) return;

        if (line.StartsWith(sentinel, StringComparison.Ordinal) && int.TryParse(line[sentinel.Length..], out int code))
        {
            itemList.Add(new(ParsedKindEnum.Exit, "", code));
            return;
        }

        itemList.Add(Wrong().IsMatch(line) ? new(ParsedKindEnum.WrongPassword, line) : new(ParsedKindEnum.Line, line));
    }
}
