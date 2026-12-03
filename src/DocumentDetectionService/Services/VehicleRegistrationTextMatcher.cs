using System.Globalization;
using System.Text;

namespace DocumentDetectionService.Services;

/// <summary>
/// Matches distinctive registration-certificate headings used in HU, SK, SI, HR, RS, RO and CZ.
/// This is a text-level check; OCR is deliberately supplied by the consuming application.
/// </summary>
internal static class VehicleRegistrationTextMatcher
{
    private static readonly string[] StrongHeadings =
    [
        "FORGALMI ENGEDÉLY",
        "OSVEDCENIE O EVIDENCII",
        "OSVEDCENIE O REGISTRACII",
        "TECHNICKY PREUKAZ",
        "PROMETNO DOVOLJENJE",
        "PROMETNA DOZVOLA",
        "SAOBRACAJNA DOZVOLA",
        "САОБРАЋАЈНА ДОЗВОЛА",
        "CERTIFICAT DE ÎNMATRICULARE",
        "CERTIFICAT DE INMATRICULARE",
        "OSVĚDČENÍ O REGISTRACI",
        "TECHNICKÝ PRŮKAZ"
    ];

    public static bool IsMatch(string recognizedText)
    {
        if (string.IsNullOrWhiteSpace(recognizedText))
            return false;

        var normalizedText = Normalize(recognizedText);
        return StrongHeadings
            .Select(Normalize)
            .Any(heading => normalizedText.Contains(heading, StringComparison.Ordinal));
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsLetterOrDigit(character))
                builder.Append(char.ToUpperInvariant(character));
            else
                builder.Append(' ');
        }

        return string.Join(' ', builder.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
