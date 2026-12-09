using CommunityToolkit.Maui.Views;

namespace AlMithaq.Shared.Controls;

public sealed class RecitationMediaElement : MediaElement
{
    public Task SeekExactlyAsync(TimeSpan position)
    {
#if ANDROID
        if (Handler?.PlatformView is global::Android.Views.ViewGroup group &&
            FindPlayer(group) is global::AndroidX.Media3.ExoPlayer.IExoPlayer player)
            player.SeekParameters = global::AndroidX.Media3.ExoPlayer.SeekParameters.Exact;
#endif
        return SeekTo(position);
    }
    public double DurationMilliseconds
    {
        get
        {
#if ANDROID
            if (Handler?.PlatformView is global::Android.Views.ViewGroup group && FindPlayer(group) is { } player)
                return Math.Max(0, player.Duration);
#elif IOS || MACCATALYST
            if (Handler?.PlatformView is UIKit.UIView view && FindPlayer(view)?.CurrentItem is { } item)
            {
                var seconds = item.Duration.Seconds;
                if (double.IsFinite(seconds)) return Math.Max(0, seconds * 1000);
            }
#endif
            return 0;
        }
    }
    public bool UsesNativeClock
    {
        get
        {
#if ANDROID
            return Handler?.PlatformView is global::Android.Views.ViewGroup group && FindPlayer(group) is not null;
#elif IOS || MACCATALYST
            return Handler?.PlatformView is UIKit.UIView view && FindPlayer(view) is not null;
#else
            return false;
#endif
        }
    }
    public double PositionMilliseconds
    {
        get
        {
#if ANDROID
            if (Handler?.PlatformView is global::Android.Views.ViewGroup group &&
                FindPlayer(group) is { } player) return player.CurrentPosition;
#elif IOS || MACCATALYST
            if (Handler?.PlatformView is UIKit.UIView view && FindPlayer(view) is { } player)
            {
                var seconds = player.CurrentTime.Seconds;
                if (double.IsFinite(seconds)) return seconds * 1000;
            }
#endif
            return Position.TotalMilliseconds;
        }
    }

#if ANDROID
    private static global::AndroidX.Media3.Common.IPlayer? FindPlayer(global::Android.Views.ViewGroup group)
    {
        if (group is global::AndroidX.Media3.UI.PlayerView playerView) return playerView.Player;
        for (var i = 0; i < group.ChildCount; i++)
            if (group.GetChildAt(i) is global::Android.Views.ViewGroup child && FindPlayer(child) is { } player)
                return player;
        return null;
    }
#elif IOS || MACCATALYST
    private static AVFoundation.AVPlayer? FindPlayer(UIKit.UIView view)
    {
        if (view.NextResponder is AVKit.AVPlayerViewController controller) return controller.Player;
        foreach (var child in view.Subviews)
            if (FindPlayer(child) is { } player) return player;
        return null;
    }
#endif
}
