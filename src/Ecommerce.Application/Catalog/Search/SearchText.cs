using System.Globalization;
using System.Text;

namespace Ecommerce.Application.Catalog.Search;

/// <summary>Text helpers for the Customer search: normalizing, splitting into words, typo distance, keyboard layout.</summary>
public static class SearchText
{
    /// <summary>
    /// Lowercase; removes Arabic diacritics and tatweel; treats أ إ آ ٱ as ا, ى as ي, ة as ه, ؤ as و, ئ as ي;
    /// Persian ک/ی as ك/ي; Arabic-Indic digits as 0-9. "أيفون" and "ايفون" become the same word.
    /// </summary>
    public static string Normalize(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var c in value.Normalize(NormalizationForm.FormKC))
        {
            if (c is 'ـ' or 'ٰ' || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark)
                continue;
            result.Append(c switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ى' or 'ئ' or 'ی' => 'ي',
                'ة' => 'ه',
                'ؤ' => 'و',
                'ک' => 'ك',
                >= '٠' and <= '٩' => (char)('0' + (c - '٠')),
                >= '۰' and <= '۹' => (char)('0' + (c - '۰')),
                _ => char.ToLowerInvariant(c)
            });
        }
        return result.ToString();
    }

    /// <summary>Normalized words. Letters and digits are split apart, so "iphone15" also matches "iphone 15".</summary>
    public static IReadOnlyList<string> Words(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return [];
        var text = Normalize(value);
        var words = new List<string>();
        var current = new StringBuilder();
        var currentIsDigit = false;
        foreach (var c in text)
        {
            if (!char.IsLetterOrDigit(c)) { Flush(); continue; }
            var isDigit = char.IsDigit(c);
            if (current.Length > 0 && isDigit != currentIsDigit) Flush();
            currentIsDigit = isDigit;
            current.Append(c);
        }
        Flush();
        return words;

        void Flush()
        {
            if (current.Length > 0) words.Add(current.ToString());
            current.Clear();
        }
    }

    /// <summary>How many typos a word of this length may have: none up to 3 letters, 1 up to 5, then 2.</summary>
    public static int AllowedTypos(int length) => length <= 3 ? 0 : length <= 5 ? 1 : 2;

    /// <summary>
    /// Damerau-Levenshtein (optimal string alignment) distance: insert, delete, replace, or swap two neighbors
    /// ("samsnug" → "samsung" is 1). Returns max + 1 as soon as the distance is known to exceed max.
    /// </summary>
    public static int Distance(string a, string b, int max)
    {
        if (Math.Abs(a.Length - b.Length) > max) return max + 1;
        var previous2 = new int[b.Length + 1];
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            var rowMin = current[0];
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                var value = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    value = Math.Min(value, previous2[j - 2] + 1);
                current[j] = value;
                rowMin = Math.Min(rowMin, value);
            }
            if (rowMin > max) return max + 1;
            (previous2, previous, current) = (previous, current, previous2);
        }
        return previous[b.Length];
    }

    // The same physical key on the English (US) and Arabic (101) keyboards. "b" types two letters: لا.
    private static readonly (char English, string Arabic)[] Keys =
    [
        ('q', "ض"), ('w', "ص"), ('e', "ث"), ('r', "ق"), ('t', "ف"), ('y', "غ"), ('u', "ع"), ('i', "ه"),
        ('o', "خ"), ('p', "ح"), ('[', "ج"), (']', "د"), ('a', "ش"), ('s', "س"), ('d', "ي"), ('f', "ب"),
        ('g', "ل"), ('h', "ا"), ('j', "ت"), ('k', "ن"), ('l', "م"), (';', "ك"), ('\'', "ط"), ('z', "ئ"),
        ('x', "ء"), ('c', "ؤ"), ('v', "ر"), ('b', "لا"), ('n', "ى"), ('m', "ة"), (',', "و"), ('.', "ز"),
        ('/', "ظ"), ('`', "ذ")
    ];

    /// <summary>
    /// Text typed with the wrong keyboard language: "hdt,k" (English keys) is "ايفون" on the Arabic layout,
    /// and "سشةسعىل" is "samsung" typed on the Arabic layout. Null when the text mixes both or nothing changes.
    /// </summary>
    public static string? SwapKeyboardLayout(string value)
    {
        var lower = value.Trim().ToLowerInvariant();
        var hasLatin = lower.Any(c => c is >= 'a' and <= 'z');
        var hasArabic = lower.Any(c => c is >= '؀' and <= 'ۿ');
        if (hasLatin == hasArabic) return null;
        var result = new StringBuilder(lower.Length);
        for (var i = 0; i < lower.Length; i++)
        {
            var c = lower[i];
            if (hasLatin)
            {
                var key = Array.FindIndex(Keys, k => k.English == c);
                result.Append(key >= 0 ? Keys[key].Arabic : c.ToString());
            }
            else if (c == 'ل' && i + 1 < lower.Length && lower[i + 1] == 'ا')
            {
                result.Append('b');
                i++;
            }
            else
            {
                var key = Array.FindIndex(Keys, k => k.Arabic.Length == 1 && k.Arabic[0] == c);
                result.Append(key >= 0 ? Keys[key].English : c);
            }
        }
        var swapped = result.ToString();
        return swapped == lower ? null : swapped;
    }
}
