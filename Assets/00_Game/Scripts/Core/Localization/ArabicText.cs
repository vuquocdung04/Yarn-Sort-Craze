using System.Text;
using System.Text.RegularExpressions;
using ArabicSupport;

public static class ArabicText
{
    private static readonly Regex Separator = new(@"<[^<>]+>|\r?\n");

    public static string Shape(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        var builder = new StringBuilder(text.Length);
        int start = 0;

        foreach (Match match in Separator.Matches(text))
        {
            AppendShaped(builder, text.Substring(start, match.Index - start));
            builder.Append(match.Value);
            start = match.Index + match.Length;
        }

        AppendShaped(builder, text.Substring(start));
        return builder.ToString();
    }

    private static void AppendShaped(StringBuilder builder, string part)
    {
        if (part.Length == 0) return;

        string visual = ArabicFixer.Fix(part, false, false);
        for (int i = visual.Length - 1; i >= 0; i--) builder.Append(visual[i]);
    }
}
