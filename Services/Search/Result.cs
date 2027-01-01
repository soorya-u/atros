namespace Atros.Services.Search;

internal enum ResultKind { Calculator, App, Setting, ControlPanel, File }

/// <summary>One row of the search panel.</summary>
/// <param name="Open">What the shell opens: a URI, a path or a program.</param>
/// <param name="Arguments">Arguments for <paramref name="Open"/>.</param>
/// <param name="IconSource">Shell parsing name whose icon the row shows; null draws a glyph.</param>
/// <param name="Path">The file behind the row, for "Open file location" and "Copy path".</param>
internal sealed record Result(
    ResultKind Kind, string Title, string Subtitle, string Open,
    string? Arguments = null, string? IconSource = null, string? Path = null)
{
    public string Key => $"{Kind}|{Title}|{Open}|{Arguments}";

    public string Tag => Kind switch
    {
        ResultKind.App => "App",
        ResultKind.File => "File",
        ResultKind.Setting => "Setting",
        ResultKind.ControlPanel => "Control Panel",
        _ => "Calculator",
    };
}
