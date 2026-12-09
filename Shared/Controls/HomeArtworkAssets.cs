namespace AlMithaq.Shared.Controls;

// Android decodes the lossless WebP assets natively. Keep the existing PNG path on other platforms.
internal static class HomeArtworkAssets
{
    public static string Name(string pngName)
    {
#if ANDROID
        return Path.ChangeExtension(pngName, ".webp");
#else
        return pngName;
#endif
    }
}
