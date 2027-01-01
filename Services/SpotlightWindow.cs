using System.Diagnostics;
using Atros.Backdrop;
using Atros.Interop;
using Atros.Services.Search;
using Atros.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Reactor;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;

namespace Atros.Services;

/// <summary>Owns the search panel's window: Win+Space shows and hides it, and it follows the height of its content.</summary>
internal sealed class SpotlightWindow : IDisposable
{
    // The panel grows downward from the top of a 720x600 box centred below the bar.
    private const double Width = 720, BoxHeight = 600, EmptyHeight = 80, Slide = 24;
    private const double SlideMs = 250, GrowMs = 190;

    private readonly ReactorWindow _window;
    private readonly nint _hwnd;
    private readonly KeyHook _keys;
    private readonly Stopwatch _clock = new();
    private double _height = EmptyHeight, _from, _to = EmptyHeight, _offset, _duration;
    private bool _open, _animating;

    public SearchIndex Index { get; } = new();

    public event Action? Shown;
    public event Action? Hidden;

    public SpotlightWindow()
    {
        var ui = DispatcherQueue.GetForCurrentThread();
        _window = ReactorApp.OpenWindow(
            new WindowSpec
            {
                Title = "Atros Search",
                Width = Width,
                Height = EmptyHeight,
                Style = WindowStyle.None,
                ResizeMode = WindowResizeMode.NoResize,
                Level = WindowLevel.AlwaysOnTop,
                ShowInTaskbar = false,
                ShowInSwitcher = false,
                ActivateOnOpen = false,
            },
            () => new Spotlight(this));

        _window.NativeWindow.SystemBackdrop = new TintedAcrylic();
        _hwnd = WinRT.Interop.WindowNative.GetWindowHandle(_window.NativeWindow);
        Popup.Style(_hwnd);
        _window.Deactivated += (_, _) => Hide();


        Index.Reload();
        _keys = new KeyHook(() => ui.TryEnqueue(Toggle));
    }

    public void Dispose()
    {
        _keys.Dispose();
        Stop();
        Index.Dispose();
    }

    public void Hide()
    {
        if (!_open) return;
        _open = false;
        Stop();
        _window.Hide();
        _height = _to = EmptyHeight;
        Hidden?.Invoke();
    }

    /// <summary>The content's height changed; the window follows at once, uncovering it as it grows.</summary>
    public void Resize(double height)
    {
        if (height <= 0 || Math.Abs(height - _to) < 0.5) return;
        _to = height;
        if (!_open) return;
        Animate(height, _offset, GrowMs);
    }

    public void Launch(Result result, bool elevated = false)
    {
        if (result.Kind == ResultKind.Calculator)
        {
            Copy(result.Open);
        }
        else
        {
            Shell.Open(elevated ? result.Path! : result.Open, result.Arguments ?? "", elevated);
        }

        Hide();
    }

    public void Reveal(Result result)
    {
        Shell.Open("explorer.exe", $"/select,\"{result.Path}\"");
        Hide();
    }

    public static void Copy(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
        Clipboard.Flush();
    }

    private void Toggle()
    {
        if (_open)
        {
            Hide();
            return;
        }

        _open = true;
        Index.Reload();
        _height = _to;
        _offset = Slide;
        Place();
        _window.Show();
        _window.Activate();
        Popup.Focus(_hwnd);
        Animate(_to, Slide, SlideMs);
        Shown?.Invoke();
    }

    private double _slideFrom;

    private void Animate(double height, double slide, double duration)
    {
        _from = _height;
        _slideFrom = slide;
        _to = height;
        _duration = duration;
        _clock.Restart();
        if (_animating) return;
        _animating = true;
        CompositionTarget.Rendering += Frame;
    }

    private void Stop()
    {
        if (!_animating) return;
        _animating = false;
        CompositionTarget.Rendering -= Frame;
    }

    private void Frame(object? sender, object e)
    {
        var t = Math.Min(1, _clock.Elapsed.TotalMilliseconds / _duration);
        var eased = 1 - Math.Pow(1 - t, 3);
        _height = _from + (_to - _from) * eased;
        _offset = _slideFrom * (1 - eased);
        Place();
        if (t >= 1) Stop();
    }

    private void Place()
    {
        var area = Popup.WorkArea();
        var scale = Popup.Scale(_hwnd);
        var width = (int)Math.Round(Width * scale);
        var x = area.Left + (area.Right - area.Left - width) / 2;
        var y = area.Top + Math.Max(0, (area.Bottom - area.Top - (int)Math.Round(BoxHeight * scale)) / 2);
        Popup.Move(_hwnd, x, y + (int)Math.Round(_offset * scale), width, (int)Math.Round(_height * scale));
    }
}
