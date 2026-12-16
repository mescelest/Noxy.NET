namespace Noxy.NET.PoE2ItemFilter.Domain.Enums;

public enum FilterColorTypeEnum
{
    Text = 0,
    Border = 1,
    Background = 2,
}

public static class ColorTypeEnumExtensions
{
    public static string ToText(this FilterColorTypeEnum comparator) => comparator switch
    {
        FilterColorTypeEnum.Text => DomainTexts.Text,
        FilterColorTypeEnum.Border => DomainTexts.Border,
        FilterColorTypeEnum.Background => DomainTexts.Background,
        _ => string.Empty
    };
}
