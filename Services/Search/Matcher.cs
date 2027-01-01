namespace Atros.Services.Search;

/// <summary>Word-wise matching and ranking. Lower scores come first.</summary>
internal static class Matcher
{
    private static readonly HashSet<string> StopWords =
    [
        "a", "an", "the", "to", "how", "do", "i", "my", "me", "on", "off", "of", "for", "in",
        "change", "open", "show", "set", "turn", "is", "can",
    ];

    public static string[] Tokens(string query)
    {
        var all = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var meaningful = all.Where(t => !StopWords.Contains(t)).ToArray();
        return meaningful.Length > 0 ? meaningful : all;
    }

    /// <summary>Returns null when <paramref name="name"/> does not match.</summary>
    public static int? Score(string[] tokens, string name, bool fuzzy)
    {
        var text = name.ToLowerInvariant();
        var query = string.Join(' ', tokens);
        if (text == query) return 0;
        if (text.StartsWith(query, StringComparison.Ordinal)) return 10;

        var words = text.Split([' ', '-', '_', '.', '(', ')', '&'], StringSplitOptions.RemoveEmptyEntries);
        if (tokens.All(t => words.Any(w => w.StartsWith(t, StringComparison.Ordinal)))) return 18;
        if (tokens.All(t => text.Contains(t, StringComparison.Ordinal))) return 26;
        return fuzzy && Subsequence(string.Concat(tokens), text) is { } penalty ? 40 + penalty : null;
    }

    private static int? Subsequence(string query, string text)
    {
        var penalty = 0;
        var last = -1;
        foreach (var letter in query)
        {
            var at = text.IndexOf(letter, last + 1);
            if (at < 0) return null;

            if (last < 0) penalty += 2 * at;
            else if (at > last + 1) penalty += 3 * (at - last - 1);
            if (at > 0 && char.IsLetterOrDigit(text[at - 1]) && at != last + 1) penalty += 14;
            last = at;
        }

        return penalty;
    }

    /// <summary>Which characters of <paramref name="text"/> the query accounts for.</summary>
    public static bool[] Marks(string[] tokens, string text)
    {
        var marks = new bool[text.Length];
        var found = false;
        foreach (var token in tokens)
        {
            var at = text.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (at < 0) continue;
            marks.AsSpan(at, token.Length).Fill(true);
            found = true;
        }

        if (found) return marks;

        var letters = string.Concat(tokens);
        var next = 0;
        for (var i = 0; i < text.Length && next < letters.Length; i++)
        {
            if (char.ToLowerInvariant(text[i]) != letters[next]) continue;
            marks[i] = true;
            next++;
        }

        if (next < letters.Length) Array.Clear(marks);
        return marks;
    }
}
