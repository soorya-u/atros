# atros

A personal, Nothing-themed Windows desktop shell: a top bar that also hosts the system tray.
It is a standalone app that runs next to rustyfiles, not a rustyfiles add-on.
Plan and open questions: `docs/TODO.md`.

## Stack

- WinUI 3 with Microsoft.UI.Reactor, at the repo root, unpackaged.
- Pure C#. Do not add `.xaml` files.
- Reactor is experimental. Keep its version pinned, and keep Win32 interop separate from UI code.

## Tools

All tools come from mise (`mise.toml`). Do not install them with winget, npm -g or cargo.
Run commands through `mise exec --` if mise is not activated.

```powershell
mise install
lefthook install                            # once per clone; pre-commit runs format, lint, build
mur check Atros.csproj                      # build + analyzers, one line per problem with a fix
winapp run . --devtools on --detach         # launch with WinUI DevTools
winapp find-ui "<query>" --source reactor   # find examples before writing a component
winapp devtools inspect -a Atros            # component tree, properties, C# call sites
winapp ui inspect -a Atros                  # UI Automation tree
winapp ui screenshot -a Atros -o shot.png
```

Run `mur check` and fix what it reports, then keep the app running and verify changes: inspect,
drive with `winapp ui invoke|set-value|send-keys`, inspect again. Every command documents itself
with `winapp <command> --help`. Prefer these over hand-rolled scripts.

## Agent files

Edit `.dotagents/`, then run `dotagents deploy`. Do not edit the generated files.
The `reactor-*` skills are copies from microsoft-ui-reactor `v0.1.0-preview.19`, and
`winui-devtools` is from winappCli `v0.9.0`. Where they suggest XAML or packaging, this file wins.

## Constraints

- No network calls from the app (no weather, no update checks).