namespace AlMithaq.Core.Logic;

// Manual browsing stays put until the next verse boundary when follow is enabled.
public sealed class ReadingFollowPolicy
{
    private bool _browsingAway;
    public void UserNavigated(bool audioActive) => _browsingAway = audioActive;
    public void PlaybackRequested() => _browsingAway = false;
    public void VerseAdvanced() => _browsingAway = false;
    public bool CanFollowAudio(bool readerActive, bool audioActive, bool followEnabled) => readerActive && audioActive && followEnabled && !_browsingAway;
}
