using DesktopPet.Modules.DesktopPet.Voice.Services;
using Xunit;

namespace DesktopPet.Voice.Tests;

public class VoiceInteractionServiceTtsTests
{
    [Fact]
    public void ReplaceNamesForTts_ReplacesOrdisWithChinese()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("Ordis 在此，请下令。");
        Assert.Equal("奥迪斯 在此，请下令。", result);
    }

    [Fact]
    public void ReplaceNamesForTts_ReplacesOperatorWithChinese()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("Operator，有什么需要吗？");
        Assert.Equal("指挥官，有什么需要吗？", result);
    }

    [Fact]
    public void ReplaceNamesForTts_ReplacesBothNames()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("Operator！Ordis 已准备就绪。");
        Assert.Equal("指挥官！奥迪斯 已准备就绪。", result);
    }

    [Fact]
    public void ReplaceNamesForTts_HandlesLowercaseOperator()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("operator 在这里");
        Assert.Equal("指挥官 在这里", result);
    }

    [Fact]
    public void ReplaceNamesForTts_PreservesOtherText()
    {
        var input = "一切都在 Ordis 中——**一切都在秩序中。**——这是一个文字游戏，Operator。";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        Assert.Contains("奥迪斯", result);
        Assert.Contains("指挥官", result);
        Assert.Contains("秩序中", result); // "秩序" should NOT be affected
    }

    [Fact]
    public void ReplaceNamesForTts_HandlesEmptyString()
    {
        var result = VoiceInteractionService.ReplaceNamesForTts("");
        Assert.Equal("", result);
    }

    [Fact]
    public void ReplaceNamesForTts_HandlesNoNames()
    {
        var input = "这是一段没有专有名词的文本。";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        Assert.Equal(input, result);
    }

    [Fact]
    public void ReplaceNamesForTts_HandlesMultipleOccurrences()
    {
        var input = "Ordis 说：Operator 好。Ordis 再次说：Operator 再见。";
        var result = VoiceInteractionService.ReplaceNamesForTts(input);
        Assert.Equal("奥迪斯 说：指挥官 好。奥迪斯 再次说：指挥官 再见。", result);
    }
}
