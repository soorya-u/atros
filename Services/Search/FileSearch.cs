using System.Runtime.InteropServices;
using Windows.Storage;
using Windows.Storage.Search;

namespace Atros.Services.Search;

/// <summary>Asks the Windows Search index about the user's own folders. Local only.</summary>
internal static class FileSearch
{
    private const int Limit = 15;

    private static readonly string[] Folders =
    [
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
    ];

    public static async Task<List<Result>> Find(string query, CancellationToken cancel)
    {
        var results = new List<Result>();
        var filter = query.Replace("\"", "").Trim();

        foreach (var path in Folders.Where(Directory.Exists))
        {
            if (results.Count >= Limit) break;
            try
            {
                var folder = await StorageFolder.GetFolderFromPathAsync(path).AsTask(cancel);
                var options = new QueryOptions(CommonFileQuery.OrderBySearchRank, ["*"])
                {
                    UserSearchFilter = filter,
                    FolderDepth = FolderDepth.Deep,
                    IndexerOption = IndexerOption.OnlyUseIndexer,
                };
                var files = await folder.CreateFileQueryWithOptions(options).GetFilesAsync(0, (uint)(Limit - results.Count)).AsTask(cancel);
                results.AddRange(files.Select(f => new Result(ResultKind.File, f.Name, f.Path, f.Path, Path: f.Path)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or COMException)
            {
                // A folder that cannot be queried contributes nothing.
            }
        }

        return results;
    }
}
