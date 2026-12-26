using System.Text.RegularExpressions;

public static class ThaiText
{
    private const string LANGUAGE = "Thai";

    private static readonly Regex ToneBeforeAm = new("([\u0E48-\u0E4B])\u0E33");

    public static bool IsActive => LocalizationManager.Language == LANGUAGE;

    public static string Shape(string text) => ToneBeforeAm.Replace(text, "\u0E4D$1\u0E32");
}
