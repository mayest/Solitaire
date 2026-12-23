namespace Solitaire.Core;
/// <summary>Counts live whole seconds and discards suspension gaps. Caller supplies activation and visibility.</summary>
public sealed class PlayClock
{
    DateTimeOffset? previous;
    public bool Tick(Session session, DateTimeOffset now, bool running)
    {
        var elapsed = previous.HasValue ? (now - previous.Value).TotalSeconds : 0;
        previous = now;
        if (!running || !session.Active || elapsed < .5 || elapsed > 2.5)
            return false;
        session.Seconds++;
        return true;
    }
    public void Reset() => previous = null;
}
