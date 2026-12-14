namespace Ecommerce.Application.Catalog.Search;

/// <summary>One visible product, as the search sees it.</summary>
public sealed record SearchDocument(int ProductId, string Name, int? BrandId, string? BrandName,
    IReadOnlyList<string> CategoryNames, IReadOnlyList<string> Skus, IReadOnlyList<string> OptionValues,
    string? ShortDescription);

/// <summary>A Category or Brand that has visible products, for suggestions.</summary>
public sealed record SearchFacet(int Id, string Name);

public sealed record SearchHit(int ProductId, double Score);

/// <summary>
/// Hits are best first. DidYouMean is the corrected text when the search fixed typos or the keyboard language,
/// e.g. "سامسونق" → "سامسونج" or "hdt,k" → "ايفون"; null when the words were found as typed.
/// </summary>
public sealed record SearchResult(IReadOnlyList<SearchHit> Hits, string? DidYouMean);

/// <summary>
/// In-memory search over the visible catalog: Arabic-insensitive, typo-tolerant, prefix-aware (for typing),
/// and able to fix text typed with the wrong keyboard language. Built once and reused for a short time.
/// Ranking: product name counts most, then brand and SKU, category, options (color, size), then the description.
/// </summary>
public sealed class CatalogSearchIndex
{
    private enum Field { Name, Brand, Sku, Category, Option, Description }

    private static readonly IReadOnlyDictionary<Field, double> Weights = new Dictionary<Field, double>
    {
        [Field.Name] = 3.0, [Field.Brand] = 2.2, [Field.Sku] = 2.0,
        [Field.Category] = 1.5, [Field.Option] = 1.0, [Field.Description] = 0.5
    };

    private sealed record Doc(int ProductId, string Name, Dictionary<string, Field> Terms);

    private readonly List<Doc> docs = [];
    // How many products use each word; used to prefer common words when correcting typos.
    private readonly Dictionary<string, int> vocabulary = new();
    private readonly IReadOnlyList<(SearchFacet Facet, IReadOnlyList<string> Words)> categories;
    private readonly IReadOnlyList<(SearchFacet Facet, IReadOnlyList<string> Words)> brands;

    public CatalogSearchIndex(IEnumerable<SearchDocument> documents, IEnumerable<SearchFacet> categoryFacets,
        IEnumerable<SearchFacet> brandFacets)
    {
        foreach (var d in documents)
        {
            var terms = new Dictionary<string, Field>();
            Add(terms, d.ShortDescription, Field.Description);
            foreach (var option in d.OptionValues) Add(terms, option, Field.Option);
            foreach (var category in d.CategoryNames) Add(terms, category, Field.Category);
            foreach (var sku in d.Skus) Add(terms, sku, Field.Sku);
            Add(terms, d.BrandName, Field.Brand);
            Add(terms, d.Name, Field.Name);
            foreach (var term in terms.Keys) vocabulary[term] = vocabulary.GetValueOrDefault(term) + 1;
            docs.Add(new(d.ProductId, d.Name, terms));
        }
        categories = categoryFacets.Select(x => (x, SearchText.Words(x.Name))).ToArray();
        brands = brandFacets.Select(x => (x, SearchText.Words(x.Name))).ToArray();
    }

    public int Count => docs.Count;

    // A word keeps the most important field it appears in (Field order = importance).
    private static void Add(Dictionary<string, Field> terms, string? text, Field field)
    {
        foreach (var word in SearchText.Words(text))
            if (!terms.TryGetValue(word, out var existing) || field < existing) terms[word] = field;
    }

    public SearchResult Search(string query)
    {
        var result = SearchWords(SearchText.Words(query));
        if (result.Hits.Count > 0) return result;
        // Nothing found: maybe the text was typed with the wrong keyboard language.
        if (SearchText.SwapKeyboardLayout(query) is { } swapped)
        {
            var retry = SearchWords(SearchText.Words(swapped));
            if (retry.Hits.Count > 0) return retry with { DidYouMean = retry.DidYouMean ?? SearchText.Normalize(swapped) };
        }
        return result;
    }

    public IReadOnlyList<SearchFacet> MatchCategories(string query, int take) => MatchFacets(categories, query, take);
    public IReadOnlyList<SearchFacet> MatchBrands(string query, int take) => MatchFacets(brands, query, take);

    private SearchResult SearchWords(IReadOnlyList<string> words)
    {
        words = words.Take(10).ToArray();
        if (words.Count == 0) return new([], null);

        // For each typed word: every catalog word it can mean, with how well it matches (1 = exact).
        var matches = words.Select(MatchVocabulary).ToArray();

        var all = new List<SearchHit>();
        var partial = new List<SearchHit>();
        foreach (var doc in docs)
        {
            double score = 0;
            var matched = 0;
            foreach (var wordMatches in matches)
            {
                double best = 0;
                foreach (var (term, quality) in wordMatches)
                    if (doc.Terms.TryGetValue(term, out var field))
                        best = Math.Max(best, quality * Weights[field]);
                if (best > 0) { matched++; score += best; }
            }
            if (matched == 0) continue;
            // A name that starts with the query ranks higher.
            if (SearchText.Normalize(doc.Name).StartsWith(words[0], StringComparison.Ordinal)) score += 0.5;
            if (matched == words.Count) all.Add(new(doc.ProductId, score));
            else if (matched * 2 >= words.Count) partial.Add(new(doc.ProductId, score / 2));
        }
        // Every word must match; if nothing matches all words, show products that match most of them.
        var hits = (all.Count > 0 ? all : partial).OrderByDescending(x => x.Score).ThenBy(x => x.ProductId).ToArray();
        return new(hits, hits.Length > 0 ? Correction(words, matches) : null);
    }

    private const double Exact = 1.0, Prefix = 0.85, OneTypo = 0.7, TwoTypos = 0.55, Inside = 0.5;

    private List<(string Term, double Quality)> MatchVocabulary(string word)
    {
        var result = new List<(string, double)>();
        var typos = SearchText.AllowedTypos(word.Length);
        foreach (var term in vocabulary.Keys)
        {
            if (term == word) { result.Add((term, Exact)); continue; }
            if (term.StartsWith(word, StringComparison.Ordinal)) { result.Add((term, word.Length >= 2 ? Prefix : Prefix / 2)); continue; }
            if (typos > 0)
            {
                // Compare with the same-length start too, so a typo while still typing ("samsu" for "samsung") works.
                var distance = Math.Min(SearchText.Distance(word, term, typos),
                    term.Length > word.Length ? SearchText.Distance(word, term[..word.Length], typos) : typos + 1);
                if (distance <= typos) { result.Add((term, distance == 1 ? OneTypo : TwoTypos)); continue; }
            }
            if (word.Length >= 3 && term.Contains(word, StringComparison.Ordinal)) result.Add((term, Inside));
        }
        return result;
    }

    /// <summary>The query with each misspelled word replaced by the catalog word it most likely means.</summary>
    private string? Correction(IReadOnlyList<string> words, IReadOnlyList<List<(string Term, double Quality)>> matches)
    {
        var corrected = new string[words.Count];
        var changed = false;
        for (var i = 0; i < words.Count; i++)
        {
            corrected[i] = words[i];
            if (matches[i].Any(m => m.Quality >= Prefix)) continue; // found as typed (or still typing)
            var best = matches[i].Where(m => m.Quality is OneTypo or TwoTypos)
                .OrderByDescending(m => m.Quality).ThenByDescending(m => vocabulary[m.Term]).ThenBy(m => m.Term)
                .Select(m => m.Term).FirstOrDefault();
            if (best is null) continue;
            corrected[i] = best;
            changed = true;
        }
        return changed ? string.Join(' ', corrected) : null;
    }

    private static IReadOnlyList<SearchFacet> MatchFacets(IReadOnlyList<(SearchFacet Facet, IReadOnlyList<string> Words)> facets,
        string query, int take)
    {
        var words = SearchText.Words(query);
        if (words.Count == 0) return [];
        return facets.Select(f => (f.Facet, Score: words.Sum(w => f.Words.Select(t =>
                    t == w ? Exact
                    : t.StartsWith(w, StringComparison.Ordinal) ? Prefix
                    : SearchText.AllowedTypos(w.Length) is var typos && typos > 0 &&
                      SearchText.Distance(w, t, typos) <= typos ? OneTypo : 0).DefaultIfEmpty(0).Max())))
            .Where(x => x.Score > 0).OrderByDescending(x => x.Score).ThenBy(x => x.Facet.Name)
            .Take(take).Select(x => x.Facet).ToArray();
    }
}
