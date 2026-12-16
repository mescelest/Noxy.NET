using Noxy.NET.Shared.Accounts;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class RegistrationModeTextTest
{
    [Fact]
    public void EveryModeHasItsOwnWords()
    {
        RegistrationModeEnum[] modeList = Enum.GetValues<RegistrationModeEnum>();

        Assert.Equal(modeList.Length, modeList.Select(RegistrationModeText.Title).Distinct().Count());
        Assert.Equal(modeList.Length, modeList.Select(RegistrationModeText.Description).Distinct().Count());
    }
}
