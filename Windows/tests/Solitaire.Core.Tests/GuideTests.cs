using System.Text.Json;
using Solitaire.Core;
using Xunit;

public class GuideTests
{
    [Fact]
    public void SharedGuideIncludesEveryGameAndGeneralTopic()
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes("Fixtures/topics.json"));
        var topics = json.RootElement.EnumerateArray().ToDictionary(t => t.GetProperty("id").GetString()!);
        var games = Enum.GetNames<Kind>().Select(name => name.ToLowerInvariant());
        foreach (var id in games.Concat(["start", "library", "tutorials", "strategy", "designs", "statistics", "faq"]))
        {
            var topic = topics[id];
            Assert.NotEmpty(topic.GetProperty("title").GetString()!);
            var sections = topic.GetProperty("sections").EnumerateArray().ToArray();
            Assert.NotEmpty(sections);
            foreach (var section in sections)
            {
                Assert.NotEmpty(section.GetProperty("heading").GetString()!);
                Assert.NotEmpty(section.GetProperty("text").GetString()!);
            }
        }
        var designs = topics["designs"].GetProperty("sections").EnumerateArray().Single(s => s.TryGetProperty("items", out _));
        Assert.Equal(12, designs.GetProperty("items").GetArrayLength());
    }
}
