using Ecommerce.Application.Catalog.Search;

namespace Ecommerce.Application.Catalog;

/// <summary>
/// The one normalization rule for every search box (Admin, Company and Customer lists), the same as the storefront
/// search: lowercase; no Arabic diacritics or tatweel; أ إ آ ٱ as ا, ى ئ ی as ي, ة as ه, ؤ as و, ک as ك; Arabic and
/// Persian digits as 0-9. Stored search columns use the same rule (see SearchNormalizationSql in Infrastructure).
/// </summary>
public static class ArabicSearch
{
    public static string Normalize(string value) => SearchText.Normalize(value).Trim();

    /// <summary>Normalized search text, or null when there is nothing to search for.</summary>
    public static string? NormalizeOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : Normalize(value) is { Length: > 0 } text ? text : null;
}
