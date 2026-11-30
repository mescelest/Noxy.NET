using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Declarations;

// A setting that is a piece of text: trimmed, not empty, and not longer than the maximum.
public record SettingDeclarationText(string Key, string Default, int MaxLength) : SettingDeclaration(Key, SettingValueTypeEnum.Text)
{
    public override object DefaultValue => Default;

    public override object ParseValue(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String) throw Invalid();

        string text = value.GetString()?.Trim() ?? string.Empty;
        if (!IsValid(text)) throw Invalid();

        return text;
    }

    public override object ReadValue(EntityUserSetting? saved)
    {
        return saved is EntityUserSettingText text && IsValid(text.Value.Trim()) ? text.Value.Trim() : Default;
    }

    public override EntityUserSetting CreateEntity(Guid userID, object value)
    {
        return new EntityUserSettingText { UserID = userID, Key = Key, Value = (string)value };
    }

    public override bool SetValue(EntityUserSetting saved, object value)
    {
        if (saved is not EntityUserSettingText text) throw WrongRowType(saved);

        string next = (string)value;
        if (text.Value == next) return false;

        text.Value = next;
        return true;
    }

    private bool IsValid(string text)
    {
        return text.Length > 0 && text.Length <= MaxLength;
    }
}
