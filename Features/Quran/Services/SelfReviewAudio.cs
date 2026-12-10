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
#elif IOS
        if (IsRecording && _iosRecorder is not null)
        {
            _iosRecorder.UpdateMeters();
            var level = Math.Pow(10, _iosRecorder.PeakPower(0) / 20d);
            _peak = Math.Max(_peak, (int)(level * 32767));
            return Math.Clamp(level * 3, 0, 1);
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
    public bool StoppedByFocus { get; private set; }
    private global::Android.Media.MediaRecorder? _recorder;
    private global::Android.Media.MediaPlayer? _player;
    private global::Android.Media.AudioManager? _manager;
    private global::Android.Media.AudioFocusRequestClass? _focus;
    private FocusListener? _listener;
    private readonly AlMithaq.Core.Logic.SelfReviewFocusPolicy _focusPolicy = new();
    private TaskCompletionSource _focusAvailable = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private sealed class FocusListener(Action<global::Android.Media.AudioFocus> changed) : Java.Lang.Object, global::Android.Media.AudioManager.IOnAudioFocusChangeListener
    { public void OnAudioFocusChange(global::Android.Media.AudioFocus change) => MainThread.BeginInvokeOnMainThread(() => changed(change)); }
    private void OnFocusChanged(global::Android.Media.AudioFocus change)
    {
        var action = _focusPolicy.Apply((int)change);
        StartupTrace.Write($"Self review focus: {change} => {action}; position={(!Loading && _player is not null ? _player.CurrentPosition : -1)}");
        switch(action)
        {
            case AlMithaq.Core.Logic.SelfReviewFocusAction.Stop: StoppedByFocus=true; Suspend(); break;
            case AlMithaq.Core.Logic.SelfReviewFocusAction.Duck: _player?.SetVolume(_focusPolicy.Volume,_focusPolicy.Volume); break;
            case AlMithaq.Core.Logic.SelfReviewFocusAction.Pause:
                if(_focusAvailable.Task.IsCompleted)_focusAvailable=new(TaskCreationOptions.RunContinuationsAsynchronously);
                if(!Loading && _player?.IsPlaying==true)_player.Pause();
                break;
            case AlMithaq.Core.Logic.SelfReviewFocusAction.Resume:
            case AlMithaq.Core.Logic.SelfReviewFocusAction.RestoreVolume:
                _player?.SetVolume(_focusPolicy.Volume,_focusPolicy.Volume);
                _focusAvailable.TrySetResult();
                if(action==AlMithaq.Core.Logic.SelfReviewFocusAction.Resume && !Loading && _player is not null && Playing is not null)_player.Start();
                break;
        }
        StartupTrace.Write($"Self review focus applied: {action}; playing={(!Loading && _player is not null && _player.IsPlaying)}; volume={_focusPolicy.Volume}");
    }
    private void AcquireFocus(bool recording = false)
    {
        _manager = global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.AudioService) as global::Android.Media.AudioManager;
        StoppedByFocus=false;_focusPolicy.Begin(recording);_focusAvailable=new(TaskCreationOptions.RunContinuationsAsynchronously);_focusAvailable.TrySetResult();
        FocusListener listener = null!;
        listener = new FocusListener(change => { if(!_disposed && ReferenceEquals(_listener,listener))OnFocusChanged(change); });
        _listener = listener;
        using var attributes = new global::Android.Media.AudioAttributes.Builder().SetUsage(global::Android.Media.AudioUsageKind.Media)!.SetContentType(global::Android.Media.AudioContentType.Speech)!.Build()!;
        _focus = new global::Android.Media.AudioFocusRequestClass.Builder(global::Android.Media.AudioFocus.GainTransient).SetAudioAttributes(attributes)!.SetOnAudioFocusChangeListener(_listener)!.Build()!;
        if (_manager?.RequestAudioFocus(_focus) != global::Android.Media.AudioFocusRequest.Granted) { ReleaseFocus(); throw new InvalidOperationException("الصوت مشغول الآن. أوقف الصوت الآخر ثم أعد المحاولة."); }
    }
    private void ReleaseFocus()
    {
        _focusPolicy.Reset();_focusAvailable.TrySetCanceled();
        if (_focus is not null) { _manager?.AbandonAudioFocusRequest(_focus); _focus.Dispose(); _focus = null; }
        _listener?.Dispose(); _listener = null; _manager = null;
    }
#endif
#if IOS
    private AVFoundation.AVAudioRecorder? _iosRecorder;
    private AVFoundation.AVPlayer? _iosPlayer;
    private bool _iosSession;
    private void ActivateIosSession(bool record)
    {
        var session = AVFoundation.AVAudioSession.SharedInstance();
        var error = session.SetCategory(record ? AVFoundation.AVAudioSessionCategory.PlayAndRecord : AVFoundation.AVAudioSessionCategory.Playback,
            record ? AVFoundation.AVAudioSessionCategoryOptions.DefaultToSpeaker : (AVFoundation.AVAudioSessionCategoryOptions)0);
        if (error is not null) throw new IOException(error.LocalizedDescription);
        session.SetActive(true, out error);
        if (error is not null) throw new IOException(error.LocalizedDescription);
        _iosSession = true;
    }
    private void ReleaseIosSession()
    {
        if (!_iosSession) return;
        _iosSession = false;
        AVFoundation.AVAudioSession.SharedInstance().SetActive(false, AVFoundation.AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation, out _);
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
            AcquireFocus(recording: true);
            _recorder = OperatingSystem.IsAndroidVersionAtLeast(31) ? new(global::Android.App.Application.Context) : new();
            _recorder.SetAudioSource(global::Android.Media.AudioSource.Mic);
            _recorder.SetOutputFormat(global::Android.Media.OutputFormat.Mpeg4);
            _recorder.SetAudioEncoder(global::Android.Media.AudioEncoder.Aac);
            _recorder.SetAudioChannels(1); _recorder.SetAudioSamplingRate(44100); _recorder.SetAudioEncodingBitRate(64000);
            _recorder.SetOutputFile(RecordingPath); _recorder.Prepare(); _recorder.Start();
            IsRecording = true; _peak = 0; _clock.Restart(); Changed?.Invoke();
        }
        catch { ReleaseRecorder(); ReleaseFocus(); Discard(); throw; }
#elif IOS
        var root = Path.Combine(FileSystem.CacheDirectory, "self-review"); Directory.CreateDirectory(root);
        RecordingPath = Path.Combine(root, Guid.NewGuid().ToString("N") + ".m4a");
        try
        {
            ActivateIosSession(true);
            using var url = Foundation.NSUrl.FromFilename(RecordingPath);
            _iosRecorder = AVFoundation.AVAudioRecorder.Create(url, new AVFoundation.AudioSettings
            {
                Format = AudioToolbox.AudioFormatType.MPEG4AAC,
                SampleRate = 44100, NumberChannels = 1, EncoderBitRate = 64000
            }, out var error);
            if (_iosRecorder is null || error is not null) throw new IOException(error?.LocalizedDescription ?? "تعذر إنشاء التسجيل.");
            _iosRecorder.MeteringEnabled = true;
            if (!_iosRecorder.PrepareToRecord() || !_iosRecorder.Record()) throw new IOException("تعذر بدء تسجيل الميكروفون.");
            IsRecording = true; _peak = 0; _clock.Restart(); Changed?.Invoke();
        }
        catch { _iosRecorder?.Dispose(); _iosRecorder = null; ReleaseIosSession(); Discard(); throw; }
#else
        throw new NotSupportedException("التسجيل غير متاح على هذا الجهاز.");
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
#elif IOS
        try { _iosRecorder?.Stop(); valid = RecordingPath is not null && File.Exists(RecordingPath) && new FileInfo(RecordingPath).Length > 100 && RecordedDuration.TotalSeconds >= 1; }
        catch (Exception ex) { Debug.WriteLine(ex); }
        finally { _iosRecorder?.Dispose(); _iosRecorder = null; ReleaseIosSession(); }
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
            await _focusAvailable.Task.WaitAsync(ct);ct.ThrowIfCancellationRequested();
            player.SetVolume(_focusPolicy.Volume,_focusPolicy.Volume);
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
#elif IOS
        var load = _playLoad = new(); var ct = load.Token;
        using var url = Path.IsPathRooted(source) ? Foundation.NSUrl.FromFilename(source) : new Foundation.NSUrl(source);
        var player = _iosPlayer = AVFoundation.AVPlayer.FromUrl(url);
        player.AudiovisualBackgroundPlaybackPolicy = AVFoundation.AVPlayerAudiovisualBackgroundPlaybackPolicy.ContinuesIfPossible;
        try
        {
            Loading = true; Playing = kind; Changed?.Invoke(); ActivateIosSession(false);
            var deadline = DateTime.UtcNow.AddSeconds(25);
            while (player.CurrentItem?.Status != AVFoundation.AVPlayerItemStatus.ReadyToPlay)
            {
                ct.ThrowIfCancellationRequested();
                if (player.Status == AVFoundation.AVPlayerStatus.Failed || player.CurrentItem?.Status == AVFoundation.AVPlayerItemStatus.Failed || DateTime.UtcNow > deadline)
                    throw new IOException("تعذر تجهيز الصوت. تحقق من الاتصال ثم أعد المحاولة.");
                await Task.Delay(80, ct);
            }
            var duration = player.CurrentItem.Duration.Seconds * 1000;
            if (double.IsFinite(duration) && (start >= duration || end is { } finish && finish > duration + 1500)) throw new IOException("توقيت المقطع لا يطابق التسجيل.");
            if (start > 0) await player.SeekAsync(CoreMedia.CMTime.FromSeconds(start / 1000d, 1000), CoreMedia.CMTime.Zero, CoreMedia.CMTime.Zero);
            ct.ThrowIfCancellationRequested(); player.Play(); Loading = false; Changed?.Invoke();
            while (!ct.IsCancellationRequested && ReferenceEquals(_iosPlayer, player))
            {
                var position = player.CurrentTime.Seconds * 1000;
                if (end is { } limit && position >= limit || double.IsFinite(duration) && position >= duration - 50) { StopPlayback(); return; }
                await Task.Delay(80, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch { if (ReferenceEquals(_iosPlayer, player)) StopPlayback(); throw; }
#else
        await Task.CompletedTask; throw new NotSupportedException("المراجعة الصوتية غير متاحة على هذا الجهاز.");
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
#elif IOS
        var player = _iosPlayer; _iosPlayer = null;
        player?.Pause(); player?.Dispose();
        if (!IsRecording) ReleaseIosSession();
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
