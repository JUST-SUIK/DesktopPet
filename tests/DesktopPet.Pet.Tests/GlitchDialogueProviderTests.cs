using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class GlitchDialogueProviderTests
{
    [Fact]
    public void GetPreset_ReturnsNonEmptyLine_ForAllTriggerTypes()
    {
        var provider = new GlitchDialogueProvider(null);
        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var args = provider.GetPreset(type);
            Assert.NotNull(args);
            Assert.NotEmpty(args.Message);
            Assert.False(args.IsAIGenerated);
        }
    }

    [Fact]
    public void GetPreset_ContainsGlitchMarker()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset(GlitchTriggerType.Entertainment);
        Assert.Contains("——", args.Message);
    }

    [Fact]
    public void GetPreset_Poke_ContainsOrdisReference()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset(GlitchTriggerType.Poke);
        Assert.Contains("Ordis", args.Message);
    }

    [Fact]
    public void GetPreset_UnknownType_ReturnsFallback()
    {
        var provider = new GlitchDialogueProvider(null);
        var args = provider.GetPreset((GlitchTriggerType)999);
        Assert.Contains("Ordis", args.Message);
    }
}
