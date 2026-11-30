using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.Test.MediaPlayer.Metadata;

public class SettingDeclarationTextTest
{
    private static readonly Guid UserID = Guid.CreateVersion7();
    private readonly SettingDeclarationText _declaration = new("Pattern", "{title}", 10);

    private static JsonElement Json(string text)
    {
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    [Fact]
    public void IsAText_WithTheDefault()
    {
        Assert.Equal(SettingValueTypeEnum.Text, _declaration.ValueType);
        Assert.Equal("{title}", _declaration.DefaultValue);
    }

    [Theory]
    [InlineData("\"a\"", "a")]
    [InlineData("\"  {artist}  \"", "{artist}")]
    [InlineData("\"0123456789\"", "0123456789")]
    public void ParseValue_TrimsTheText(string json, string expected)
    {
        Assert.Equal(expected, _declaration.ParseValue(Json(json)));
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("\"01234567890\"")]
    [InlineData("\"  01234567890  \"")]
    [InlineData("5")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void ParseValue_RefusesEmptyTooLongAndNotText(string json)
    {
        Assert.Throws<InvalidSettingValueException>(() => _declaration.ParseValue(Json(json)));
    }

    [Fact]
    public void ReadValue_NoRowOrARowOfAnotherType_IsTheDefault()
    {
        Assert.Equal("{title}", _declaration.ReadValue(null));
        Assert.Equal("{title}", _declaration.ReadValue(new EntityUserSettingInteger { UserID = UserID, Key = "Pattern", Value = 3 }));
    }

    [Fact]
    public void ReadValue_ASavedValueThatIsNoLongerValid_IsTheDefault()
    {
        Assert.Equal("{title}", _declaration.ReadValue(new EntityUserSettingText { UserID = UserID, Key = "Pattern", Value = "01234567890" }));
        Assert.Equal("{title}", _declaration.ReadValue(new EntityUserSettingText { UserID = UserID, Key = "Pattern", Value = " " }));
    }

    [Fact]
    public void ReadValue_ASavedValue_IsReturned()
    {
        Assert.Equal("{artist}", _declaration.ReadValue(new EntityUserSettingText { UserID = UserID, Key = "Pattern", Value = "{artist}" }));
    }

    [Fact]
    public void CreateEntity_AndSetValue_RoundTrip()
    {
        EntityUserSetting entity = _declaration.CreateEntity(UserID, "{album}");

        Assert.Equal("{album}", Assert.IsType<EntityUserSettingText>(entity).Value);
        Assert.False(_declaration.SetValue(entity, "{album}"));
        Assert.True(_declaration.SetValue(entity, "{title}"));
        Assert.Equal("{title}", ((EntityUserSettingText)entity).Value);
    }

    [Fact]
    public void SetValue_OnARowOfAnotherType_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _declaration.SetValue(new EntityUserSettingInteger { UserID = UserID, Key = "Pattern", Value = 1 }, "x"));
    }
}
