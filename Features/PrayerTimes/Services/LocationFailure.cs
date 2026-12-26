namespace AlMithaq.Features.PrayerTimes.Services;

public static class LocationFailure
{
    public static bool IsConnectionError(Exception error)
    {
        if (error is HttpRequestException or System.Net.Sockets.SocketException or TimeoutException
            || error is IOException) return true;
#if ANDROID
        if (error is Java.IO.IOException) return true;
#endif
        return error.InnerException is { } inner && IsConnectionError(inner);
    }
    public static string Message(Exception error) => error switch
    {
        LocationTimeZoneUnavailableException => error.Message,
        OperationCanceledException => "لم يكتمل تحديد الموقع في الوقت المتاح. تأكد من تشغيل GPS وأعد المحاولة.",
        _ when IsConnectionError(error) => "تعذر الاتصال بخدمة تحديد الموقع. تحقق من الإنترنت وأعد المحاولة.",
        _ => "تعذر تحديد الموقع الآن. تأكد من تشغيل GPS والسماح بإذن الموقع، ثم أعد المحاولة."
    };
}
