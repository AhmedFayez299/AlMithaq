namespace AlMithaq.Core.Logic;

public enum SelfReviewFocusAction { None, Duck, Pause, Resume, RestoreVolume, Stop }

// Android focus event values: gain=1, loss=-1, transient=-2, transient-can-duck=-3.
// Kept platform-independent so interruptions and explicit-stop behavior can be tested.
public sealed class SelfReviewFocusPolicy
{
    private bool _active, _recording;
    public bool Paused { get; private set; }
    public float Volume { get; private set; } = 1;
    public void Begin(bool recording){Reset();_active=true;_recording=recording;}
    public void Reset(){_active=false;_recording=false;Paused=false;Volume=1;}
    public SelfReviewFocusAction Apply(int change)
    {
        if(!_active)return SelfReviewFocusAction.None;
        if(change==-1 || _recording && change<0){Reset();return SelfReviewFocusAction.Stop;}
        if(change==-3){Volume=.25f;return SelfReviewFocusAction.Duck;}
        if(change==-2){Paused=true;return SelfReviewFocusAction.Pause;}
        if(change==1){var resume=Paused;Paused=false;Volume=1;return resume?SelfReviewFocusAction.Resume:SelfReviewFocusAction.RestoreVolume;}
        return SelfReviewFocusAction.None;
    }
}
