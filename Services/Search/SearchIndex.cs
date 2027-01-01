using System.Collections.Concurrent;
using Atros.Interop;

namespace Atros.Services.Search;

/// <summary>The installed apps and their icons, plus the ranking of everything that needs no disk search.</summary>
internal sealed class SearchIndex : IDisposable
{
    private const int MaxApps = 30, MaxSettings = 30, MaxTools = 20;

    // The shell wants one single-threaded apartment, off the UI thread.
    private readonly BlockingCollection<Action> _shell = [];
    private readonly ConcurrentDictionary<string, Task<IconPixels?>> _icons = new();
    private volatile Result[] _apps = [];

    public SearchIndex()
    {
        var thread = new Thread(() =>
        {
            foreach (var work in _shell.GetConsumingEnumerable()) work();
        })
        { IsBackground = true, Name = "Shell" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public void Dispose() => _shell.CompleteAdding();

    public void Reload() => _shell.Add(() =>
    {
        var apps = ShellApps.Apps()
            .Where(a => !a.Id.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            .Select(a => new Result(
                ResultKind.App, a.Name,
                Kind(a),
                "shell:AppsFolder\\" + a.Id,
                IconSource: "shell:AppsFolder\\" + a.Id,
                Path: File.Exists(a.Target) ? a.Target : null))
            .ToList();

        var downloads = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        apps.Add(new Result(ResultKind.App, "Downloads", downloads, downloads, IconSource: downloads, Path: downloads));

        _apps = apps.DistinctBy(a => a.Title, StringComparer.OrdinalIgnoreCase).ToArray();
    });

    // The Applications folder also lists the manuals and web links that programs install.
    private static string Kind(ShellApp app) => System.IO.Path.GetExtension(app.Target ?? app.Id).ToLowerInvariant() switch
    {
        ".txt" or ".pdf" or ".chm" or ".rtf" or ".md" or ".doc" or ".docx" => "Document",
        ".url" or ".htm" or ".html" => "Web link",
        _ => "App",
    };

    public Task<IconPixels?> Icon(string source, int size) => _icons.GetOrAdd($"{size}|{source}", _ =>
    {
        var icon = new TaskCompletionSource<IconPixels?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _shell.Add(() => icon.SetResult(ShellApps.Icon(source, size)));
        return icon.Task;
    });

    public List<Result> Find(string query)
    {
        var results = new List<Result>();
        var tokens = Matcher.Tokens(query);
        if (tokens.Length == 0) return results;

        if (Calculator.Answer(query) is { } answer)
            results.Add(new Result(ResultKind.Calculator, answer, query.Trim(), answer));

        var apps = _apps
            .Select(a => (Result: a, Score: Best(Matcher.Score(tokens, a.Title, fuzzy: true), ExeScore(tokens, a))))
            .Where(a => a.Score is not null)
            .OrderBy(a => a.Score).ThenBy(a => a.Result.Title.Length)
            .Take(MaxApps);
        results.AddRange(apps.Select(a => a.Result));

        results.AddRange(Entries(tokens, ResultKind.Setting, MaxSettings));
        results.AddRange(Entries(tokens, ResultKind.ControlPanel, MaxTools));
        return results;
    }

    private static int? ExeScore(string[] tokens, Result app) =>
        app.Path is null ? null : Matcher.Score(tokens, System.IO.Path.GetFileNameWithoutExtension(app.Path), fuzzy: false) + 15;

    private static int? Best(int? a, int? b) => a is null ? b : b is null ? a : Math.Min(a.Value, b.Value);

    // Every word must appear in the title or its keywords; title matches rank first.
    private static IEnumerable<Result> Entries(string[] tokens, ResultKind kind, int limit) => Catalog.Entries
        .Where(e => e.Result.Kind == kind)
        .Where(e => tokens.All(t => $"{e.Result.Title} {e.Keywords}".Contains(t, StringComparison.OrdinalIgnoreCase)))
        .OrderBy(e => Matcher.Score(tokens, e.Result.Title, fuzzy: false) ?? 30)
        .ThenBy(e => e.Result.Title.Length)
        .Take(limit)
        .Select(e => e.Result);
}
