using Solitaire.Core;
using Xunit;
public class ClockTests
{
    [Fact]
    public void FakeClockExcludesModalPauseAndSleep()
    {
        var s = Session.Create(Kind.FreeCell, 1);
        var clock = new PlayClock();
        var now = DateTimeOffset.UnixEpoch;
        Assert.False(clock.Tick(s, now, true));
        Assert.False(clock.Tick(s, now.AddSeconds(1), true));
        s.Play(s.Board.Moves()[0]);
        Assert.True(clock.Tick(s, now.AddSeconds(2), true));
        Assert.False(clock.Tick(s, now.AddSeconds(3), false));
        Assert.False(clock.Tick(s, now.AddMinutes(5), true));
        Assert.True(clock.Tick(s, now.AddMinutes(5).AddSeconds(1), true));
        Assert.Equal(2, s.Seconds);
    }
    [Fact]
    public void InvalidLocationsAreNoOps()
    {
        foreach (var kind in Enum.GetValues<Kind>())
        {
            var s = Session.Create(kind, 1);
            string json = Session.Encode(s);
            Assert.False(s.Play(new(new(Zone.Column, 99), 1, new(Zone.Home, -1))));
            Assert.Equal(json, Session.Encode(s));
        }
    }
}
