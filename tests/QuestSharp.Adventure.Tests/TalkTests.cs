using QuestSharp.Adventure.Parsing;
using QuestSharp.Adventure.Play;
namespace QuestSharp.Adventure.Tests;
public class TalkTests
{
    [Theory]
    [InlineData(null, "rattler")]
    [InlineData("rattler", null)]
    [InlineData("rattler", "rattler")]
    [InlineData(null, null)]
    public async Task Talk_shapes(string? obj, string? target)
    {
        await using var s = await GameSession.StartAsync(Ep01Tests.Ep01(), null, new GameStartOptions { Room = "street", ShowIntro = false });
        var r = await s.ExecuteAsync(new ParsedCommand("talk", obj, target));
        Assert.Contains("Mantis", string.Join("\n", r.Lines));
    }
}
