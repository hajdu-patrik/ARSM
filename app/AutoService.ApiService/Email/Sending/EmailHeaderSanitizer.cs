using System.Text;

namespace AutoService.ApiService.Email.Sending;

/** Defence in depth: the subject ends up in an RFC 5322 header, so a CR/LF that slipped
    past the templates must never add a header. */
public static class EmailHeaderSanitizer
{
    public const int MaxSubjectCodePoints = 250;

    private const string Ellipsis = "\u2026";

    /** One header-safe line, cut by code points so a surrogate pair is never split. */
    public static string SanitizeSubject(string subject)
    {
        var collapsed = CollapseToSingleLine(subject);
        var codePoints = 0;
        var cutIndex = 0;
        var index = 0;

        foreach (var rune in collapsed.EnumerateRunes())
        {
            if (codePoints == MaxSubjectCodePoints - 1)
            {
                cutIndex = index;
            }

            codePoints++;
            index += rune.Utf16SequenceLength;
        }

        return codePoints <= MaxSubjectCodePoints
            ? collapsed
            : collapsed[..cutIndex].TrimEnd() + Ellipsis;
    }

    /** Replaces control characters and line separators with a space and collapses whitespace runs. */
    private static string CollapseToSingleLine(string value)
    {
        var builder = new StringBuilder(value.Length);
        var pendingSpace = false;

        foreach (var c in value)
        {
            if (char.IsControl(c) || c is '\u2028' or '\u2029' || char.IsWhiteSpace(c))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }
}
