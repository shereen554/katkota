namespace Ecommerce.Infrastructure.Persistence;

/// <summary>
/// SQL twin of ArabicSearch.Normalize, for search columns that the database fills (computed columns, backfills).
/// Characters are compared in a binary collation so REPLACE matches exactly. Search columns keep that binary collation:
/// both sides are already normalized and lowercase, and a binary "contains" is many times faster than a linguistic one
/// (Admin user search on 50k users: 250-1960 ms -> 35-65 ms).
/// </summary>
internal static class SearchNormalization
{
    public const string Collation = "Latin1_General_100_BIN2";

    public static string Sql(string source)
    {
        var e = $"({source}) COLLATE {Collation}";
        void Replace(int from, string to) => e = $"REPLACE({e}, NCHAR({from}), {to})";
        foreach (var alef in new[] { 0x0623, 0x0625, 0x0622, 0x0671 }) Replace(alef, "NCHAR(1575)"); // ا
        foreach (var yeh in new[] { 0x0649, 0x0626, 0x06CC }) Replace(yeh, "NCHAR(1610)");          // ي
        Replace(0x0629, "NCHAR(1607)"); // ة -> ه
        Replace(0x0624, "NCHAR(1608)"); // ؤ -> و
        Replace(0x06A9, "NCHAR(1603)"); // ک -> ك
        Replace(0x0640, "N''");         // tatweel
        Replace(0x0670, "N''");         // superscript alef
        for (var mark = 0x064B; mark <= 0x065F; mark++) Replace(mark, "N''"); // diacritics
        for (var digit = 0; digit <= 9; digit++)
        {
            Replace(0x0660 + digit, $"N'{digit}'"); // Arabic-Indic digits
            Replace(0x06F0 + digit, $"N'{digit}'"); // Persian digits
        }
        return $"LOWER({e})";
    }

    /// <summary>One "contains" pattern per word: every word must appear, in any order ("شاشة 55" finds "شاشة سامسونج 55").</summary>
    public static IReadOnlyList<string> WordPatterns(string normalized) =>
        normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Distinct().Select(ContainsPattern).ToArray();

    /// <summary>LIKE pattern for "contains", with %, _, [ and \ escaped (use escape character \).</summary>
    public static string ContainsPattern(string normalized) =>
        "%" + normalized.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[") + "%";
}
