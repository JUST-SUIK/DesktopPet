using DesktopPet.Modules.DesktopPet.Voice.Models;
using DesktopPet.Modules.DesktopPet.Voice.Services;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// 边界测试：VoiceInteractionService TTS 名称替换 + 配置边界
/// </summary>
public class VoiceBoundaryTests
{
    // ──────────────── ReplaceNamesForTts 边界 ────────────────

    [Fact]
    public void ReplaceNamesForTts_Ordis_ShouldReplace()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("Ordis 在此");
        result.Should().Be("奥迪斯 在此");
    }

    [Fact]
    public void ReplaceNamesForTts_Operator_ShouldReplace()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("Operator 你好");
        result.Should().Be("指挥官 你好");
    }

    [Fact]
    public void ReplaceNamesForTts_BothNames_ShouldReplace()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("Operator！Ordis 已准备就绪。");
        result.Should().Be("指挥官！奥迪斯 已准备就绪。");
    }

    [Fact]
    public void ReplaceNamesForTts_LowercaseOperator_ShouldReplace()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("operator 在这里");
        result.Should().Be("指挥官 在这里");
    }

    [Fact]
    public void ReplaceNamesForTts_EmptyString_ShouldReturnEmpty()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("");
        result.Should().BeEmpty();
    }

    [Fact]
    public void ReplaceNamesForTts_NoNames_ShouldReturnSame()
    {
        var input = "这是一段没有专有名词的文本。";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        result.Should().Be(input);
    }

    [Fact]
    public void ReplaceNamesForTts_MultipleOccurrences_ShouldReplaceAll()
    {
        var input = "Ordis 说：Operator 好。Ordis 再次说：Operator 再见。";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        result.Should().Be("奥迪斯 说：指挥官 好。奥迪斯 再次说：指挥官 再见。");
    }

    [Fact]
    public void ReplaceNamesForTts_PreservesOtherText()
    {
        var input = "一切都在 Ordis 中——**一切都在秩序中。**——这是一个文字游戏，Operator。";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        result.Should().Contain("奥迪斯");
        result.Should().Contain("指挥官");
        result.Should().Contain("秩序中"); // Not affected
    }

    [Fact]
    public void ReplaceNamesForTts_VeryLongText_ShouldWork()
    {
        var input = new string('A', 10000) + "Ordis" + new string('B', 10000);
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        result.Should().Contain("奥迪斯");
        result.Length.Should().Be(20003); // "Ordis" (5) -> "奥迪斯" (3) + 2 chars difference... actually same length in Unicode
    }

    [Fact]
    public void ReplaceNamesForTts_SpecialCharacters_ShouldPreserve()
    {
        var input = "🎉 Ordis 最棒！💯 Operator 加油！";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        result.Should().Contain("🎉");
        result.Should().Contain("💯");
        result.Should().Contain("奥迪斯");
        result.Should().Contain("指挥官");
    }

    // ──────────────── VoiceConfig 默认值边界 ────────────────

    [Fact]
    public void VoiceConfig_DefaultValues_ShouldBeSane()
    {
        var config = new VoiceConfig();

        config.TtsEnabled.Should().BeTrue();
        config.MimoTtsEnabled.Should().BeTrue();
        config.MimoTtsTimeoutSeconds.Should().BeGreaterThan(0);
        config.SttEnabled.Should().BeTrue();
        config.AutoSpeakResponse.Should().BeTrue();
        config.SilenceTimeoutSeconds.Should().BeGreaterThan(0);
    }
}
