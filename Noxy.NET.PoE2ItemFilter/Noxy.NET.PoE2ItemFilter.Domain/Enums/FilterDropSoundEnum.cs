namespace Noxy.NET.PoE2ItemFilter.Domain.Enums;

// What a block says about the sound an item makes when it drops. DisableDropSound and EnableDropSound are two rules of the filter language, but a block has one say in it: never both.
public enum FilterDropSoundEnum
{
    // The block says nothing; the sound is what the game or an earlier block gives.
    Default,

    // DisableDropSound.
    Disabled,

    // EnableDropSound.
    Enabled
}
