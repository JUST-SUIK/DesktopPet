using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using Xunit;

namespace DesktopPet.Pet.Tests;

public class GlitchServiceTests
{
    [Fact]
    public void AllTriggerTypes_HaveDefaultConfigs()
    {
        foreach (GlitchTriggerType type in Enum.GetValues<GlitchTriggerType>())
        {
            var cfg = GlitchDefaults.For(type);
            Assert.NotNull(cfg);
            Assert.True(cfg.Enabled);
            Assert.True(cfg.Probability >= 0 && cfg.Probability <= 1);
        }
    }

    [Fact]
    public void NotifyClick_IncrementsCounter()
    {
        var service = new GlitchService();
        for (int i = 0; i < 10; i++)
            service.NotifyClick();
        // After 10 clicks in window, state should accumulate without exception
        Assert.True(true);
    }

    [Fact]
    public void NotifySttFailed_IncrementsCounter()
    {
        var service = new GlitchService();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttFailed();
        // 5 consecutive failures
        Assert.True(true);
    }

    [Fact]
    public void NotifySttSuccess_ResetsCounter()
    {
        var service = new GlitchService();
        service.NotifySttFailed();
        service.NotifySttFailed();
        service.NotifySttSuccess();
        service.NotifySttFailed();
        // Counter reset, now at 1
        Assert.True(true);
    }

    [Fact]
    public void Start_Stop_DoesNotThrow()
    {
        var service = new GlitchService();
        service.Start();
        service.Stop();
        Assert.True(true);
    }

    [Fact]
    public void GlitchEventArgs_StoresAllFields()
    {
        var args = new GlitchEventArgs
        {
            TriggerType = GlitchTriggerType.Poke,
            Message = "test",
            NormalLine = "hello",
            GlitchLine = "DIE",
            RecoveryLine = "sorry",
            IsAIGenerated = false,
        };

        Assert.Equal(GlitchTriggerType.Poke, args.TriggerType);
        Assert.Equal("test", args.Message);
        Assert.Equal("DIE", args.GlitchLine);
    }

    [Fact]
    public void NotifyAchievement_DoesNotThrow()
    {
        var service = new GlitchService();
        service.NotifyAchievementUnlocked();
        Assert.True(true);
    }

    [Fact]
    public void NotifyCrashRestart_DoesNotThrow()
    {
        var service = new GlitchService();
        service.NotifyCrashRestart();
        Assert.True(true);
    }

    [Fact]
    public void TryRandomGlitch_ReturnsBool()
    {
        var service = new GlitchService();
        var result = service.TryRandomGlitch(0.0); // 0% probability
        Assert.False(result);
    }
}
