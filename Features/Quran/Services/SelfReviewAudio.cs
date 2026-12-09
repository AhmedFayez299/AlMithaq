using System.Diagnostics;

namespace AlMithaq.Features.Quran.Services;

// Session-owned recorder: no background recording, uploads, models, or automatic grading.
internal sealed class SelfReviewAudio : IDisposable
{
    public event Action? Changed;
    public string? RecordingPath { get; private set; }
    public bool Saved { get; private set; }
    public bool IsRecording { get; private set; }
    public string? Playing { get; private set; }
    public bool Loading { get; private set; }
    public TimeSpan RecordedDuration { get; private set; }
    public TimeSpan Elapsed => IsRecording ? _clock.Elapsed : RecordedDuration;
    private int _peak;
    public bool HasInput => _peak >= 100;
    public double SampleInput()
    {
#if ANDROID
        if (IsRecording && _recorder is not null)
        {
            try { var amplitude = _recorder.MaxAmplitude; _peak = Math.Max(_peak, amplitude); return Math.Clamp(amplitude / 10000d, 0, 1); }
            catch (Java.Lang.IllegalStateException) { }
        }
#endif
        return 0;
    }
    private readonly Stopwatch _clock = new();
    private bool _disposed;
    private CancellationTokenSource? _playLoad;
    public SelfReviewAudio()
    {
        // Remove abandoned temporary attempts after a process kill; saved audio lives elsewhere.
        var root = Path.Combine(FileSystem.CacheDirectory, "self-review");
        if (Directory.Exists(root)) foreach (var path in Directory.GetFiles(root, "*.m4a"))
            if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _))
                try { File.Delete(path); } catch (IOException ex) { Debug.WriteLine(ex); }
    }
#if ANDROID
    private global::Android.Media.MediaRecorder? _recorder;
    private global::Android.Media.MediaPlayer? _player;
    private global::Android.Media.AudioManager? _manager;
    private global::Android.Media.AudioFocusRequestClass? _focus;
    private FocusListener? _listener;
    private sealed class FocusListener(Action lost) : Java.Lang.Object, global::Android.Media.AudioManager.IOnAudioFocusChangeListener
    { public void OnAudioFocusChange(global::Android.Media.AudioFocus change) { if ((int)change < 0) MainThread.BeginInvokeOnMainThread(lost); } }
    private void AcquireFocus()
    {
        _manager = global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.AudioService) as global::Android.Media.AudioManager;
        _listener = new FocusListener(Suspend);
        using var attributes = new global::Android.Media.AudioAttributes.Builder().SetUsage(global::Android.Media.AudioUsageKind.Media)!.SetContentType(global::Android.Media.AudioContentType.Speech)!.Build()!;
        _focus = new global::Android.Media.AudioFocusRequestClass.Builder(global::Android.Media.AudioFocus.GainTransient).SetAudioAttributes(attributes)!.SetOnAudioFocusChangeListener(_listener)!.Build()!;
        if (_manager?.RequestAudioFocus(_focus) != global::Android.Media.AudioFocusRequest.Granted) { ReleaseFocus(); throw new InvalidOperationException("الصوت مشغول الآن. أوقف الصوت الآخر ثم أعد المحاولة."); }
    }
    private void ReleaseFocus()
    {
        if (_focus is not null) { _manager?.AbandonAudioFocusRequest(_focus); _focus.Dispose(); _focus = null; }
        _listener?.Dispose(); _listener = null; _manager = null;
    }
#endif
    public void StartRecording()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        StopPlayback();
        Discard();
#if ANDROID
        var root = Path.Combine(FileSystem.CacheDirectory, "self-review"); Directory.CreateDirectory(root);
        RecordingPath = Path.Combine(root, Guid.NewGuid().ToString("N") + ".m4a");
        try
        {
            AcquireFocus();
            _recorder = OperatingSystem.IsAndroidVersionAtLeast(31) ? new(global::Android.App.Application.Context) : new();
            _recorder.SetAudioSource(global::Android.Media.AudioSource.Mic);
            _recorder.SetOutputFormat(global::Android.Media.OutputFormat.Mpeg4);
            _recorder.SetAudioEncoder(global::Android.Media.AudioEncoder.Aac);
            _recorder.SetAudioChannels(1); _recorder.SetAudioSamplingRate(44100); _recorder.SetAudioEncodingBitRate(64000);
            _recorder.SetOutputFile(RecordingPath); _recorder.Prepare(); _recorder.Start();
            IsRecording = true; _peak = 0; _clock.Restart(); Changed?.Invoke();
        }
        catch { ReleaseRecorder(); ReleaseFocus(); Discard(); throw; }
#else
        throw new NotSupportedException("التسجيل متاح حاليًا في نسخة أندرويد.");
#endif
    }
    public bool StopRecording()
    {
        if (!IsRecording) return RecordingPath is not null;
        SampleInput(); IsRecording = false; _clock.Stop(); RecordedDuration = _clock.Elapsed;
        var valid = false;
#if ANDROID
        try { _recorder?.Stop(); valid = RecordingPath is not null && new FileInfo(RecordingPath).Length > 100 && RecordedDuration.TotalSeconds >= 1; }
        catch (Exception ex) { Debug.WriteLine(ex); }
        finally { ReleaseRecorder(); ReleaseFocus(); }
#endif
        if (!valid) Discard(); Changed?.Invoke(); return valid;
    }
#if ANDROID
    private void ReleaseRecorder() { try { _recorder?.Release(); } finally { _recorder?.Dispose(); _recorder = null; } }
#endif
    public async Task PlayAsync(string source, string kind, long start = 0, long? end = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        StopRecording(); StopPlayback();
#if ANDROID
        var load = _playLoad = new(); var ct = load.Token;
        var player = _player = new global::Android.Media.MediaPlayer();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        player.Prepared += (_, _) => ready.TrySetResult();
        player.Error += (_, e) => { e.Handled = true; ready.TrySetException(new IOException("تعذّر تشغيل الصوت. تحقق من اتصالك أو جرّب قارئًا آخر.")); if (!Loading) StopPlayback(); };
        player.Completion += (_, _) => StopPlayback();
        try
        {
            Loading = true; Playing = kind; Changed?.Invoke();
            await AlMithaq.Platforms.Android.SelfReviewPlaybackService.StartAsync(StopPlayback);
            ct.ThrowIfCancellationRequested(); AcquireFocus();
            player.SetWakeMode(global::Android.App.Application.Context, global::Android.OS.WakeLockFlags.Partial);
            using var attributes = new global::Android.Media.AudioAttributes.Builder().SetUsage(global::Android.Media.AudioUsageKind.Media)!.SetContentType(global::Android.Media.AudioContentType.Speech)!.Build();
            player.SetAudioAttributes(attributes); player.SetDataSource(source); player.PrepareAsync();
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(25), ct); ct.ThrowIfCancellationRequested();
            if (start >= player.Duration || end is { } finish && finish > player.Duration + 1500) throw new IOException("توقيت المقطع لا يطابق هذا التسجيل. اختر قارئًا آخر.");
            if (start > 0)
            {
                var seek = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                player.SeekComplete += (_, _) => seek.TrySetResult();
                player.SeekTo(start, global::Android.Media.MediaPlayerSeekMode.Closest);
                await seek.Task.WaitAsync(TimeSpan.FromSeconds(8), ct); ct.ThrowIfCancellationRequested();
            }
            player.Start(); Loading = false; StartupTrace.Write($"Self review clip: {kind} {start}–{end}"); Changed?.Invoke();
            // A short-lived timer exists only while this clip plays; never an idle polling loop.
            while (!ct.IsCancellationRequested && ReferenceEquals(_player, player))
            {
                if (end is { } limit && player.CurrentPosition >= limit) { StartupTrace.Write($"Self review range ended: {player.CurrentPosition} / {limit}"); StopPlayback(); return; }
                await Task.Delay(80, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch { if (ReferenceEquals(_player, player)) StopPlayback(); throw; }
#else
        await Task.CompletedTask; throw new NotSupportedException("المراجعة الصوتية متاحة حاليًا على أندرويد.");
#endif
    }
    public void StopPlayback()
    {
        _playLoad?.Cancel(); _playLoad?.Dispose(); _playLoad = null;
#if ANDROID
        AlMithaq.Platforms.Android.SelfReviewPlaybackService.Stop();
        var player = _player; _player = null;
        if (player is not null) { try { player.Release(); } finally { player.Dispose(); } }
        if (!IsRecording) ReleaseFocus();
#endif
        Playing = null; Loading = false; Changed?.Invoke();
    }
    public void Suspend() { StopRecording(); StopPlayback(); }
    public void Discard()
    {
        if (IsRecording) StopRecording();
        if (!Saved && RecordingPath is not null) File.Delete(RecordingPath);
        RecordingPath = null; Saved = false; RecordedDuration = TimeSpan.Zero;
    }
    public void Keep(string destination)
    {
        if (IsRecording || RecordingPath is null || Saved) return;
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(RecordingPath, destination, false);
        var temporary = RecordingPath; RecordingPath = destination; Saved = true; File.Delete(temporary); Changed?.Invoke();
    }
    public void Dispose() { if (_disposed) return; _disposed = true; Suspend(); Discard(); Changed = null; }
}
