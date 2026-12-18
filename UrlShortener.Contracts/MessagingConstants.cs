namespace UrlShortener.Contracts;

public static class MessagingConstants
{
    public const string Exchange = "url.events";

    public const string UrlClickedRoutingKey =
        "url.clicked";

    public const string AnalyticsQueue =
        "analytics.url-clicked";
}