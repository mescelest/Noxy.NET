using System.Text.RegularExpressions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// A key with the modifiers held, in the text the settings keep and the browser layer raises: the set modifiers (Ctrl, Alt, Shift, Meta, in that order) and the KeyboardEvent.code, joined by plus, as in "Ctrl+KeyK".
public sealed partial record KeyCombo(bool Ctrl, bool Alt, bool Shift, bool Meta, string Code)
{
    private const string CtrlName = "Ctrl";
    private const string AltName = "Alt";
    private const string ShiftName = "Shift";
    private const string MetaName = "Meta";
    private const char Separator = '+';
    private const string LetterPrefix = "Key";
    private const string DigitPrefix = "Digit";

    public bool HasModifier => Ctrl || Alt || Shift || Meta;

    // For the screen: the code of a letter or a digit key without its prefix, so "Ctrl+KeyK" shows as "Ctrl+K".
    public string Display => string.Join(Separator, ModifierNameList().Append(ShortCode));

    private string ShortCode
    {
        get
        {
            foreach (string prefix in (string[])[LetterPrefix, DigitPrefix])
            {
                if (Code.StartsWith(prefix, StringComparison.Ordinal) && Code.Length == prefix.Length + 1) return Code[prefix.Length..];
            }

            return Code;
        }
    }

    // Null for blank text, a modifier that is unknown, repeated or out of order, and a code that is missing or is not letters and digits (a modifier is not a code).
    public static KeyCombo? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        string[] partList = text.Trim().Split(Separator);
        string code = partList[^1];
        if (!CodePattern().IsMatch(code) || code is CtrlName or AltName or ShiftName or MetaName) return null;

        string[] orderList = [CtrlName, AltName, ShiftName, MetaName];
        int last = -1;
        foreach (string modifier in partList[..^1])
        {
            int index = Array.IndexOf(orderList, modifier);
            if (index <= last) return null;

            last = index;
        }

        List<string> modifierList = [.. partList[..^1]];

        return new(modifierList.Contains(CtrlName), modifierList.Contains(AltName), modifierList.Contains(ShiftName), modifierList.Contains(MetaName), code);
    }

    public override string ToString()
    {
        return string.Join(Separator, ModifierNameList().Append(Code));
    }

    private List<string> ModifierNameList()
    {
        List<string> nameList = [];
        if (Ctrl) nameList.Add(CtrlName);
        if (Alt) nameList.Add(AltName);
        if (Shift) nameList.Add(ShiftName);
        if (Meta) nameList.Add(MetaName);

        return nameList;
    }

    // What KeyboardEvent.code holds: "KeyK", "Digit1", "F5", "ArrowUp", "Space".
    [GeneratedRegex("^[A-Za-z0-9]+$")]
    private static partial Regex CodePattern();
}
