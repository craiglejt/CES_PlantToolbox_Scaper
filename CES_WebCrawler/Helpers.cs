using System.Net;

namespace CES_WebCrawler;

internal static class Helpers
{
    public static string CleanupString(string str) =>
        WebUtility.HtmlDecode(str).Trim();
}
