using Atros.Interop;
using Microsoft.UI.Xaml;

namespace Atros.Services;

/// <summary>
/// Follows the colours of the frontmost maximized window. Window events trigger a sample at once and again
/// after animations settle; a slow poll, only while a window is maximized, catches in-app colour changes.
/// </summary>
internal sealed class TitleBarTint : IDisposable
{
    private const int ThrottleMs = 100;
    private static readonly TimeSpan Soon = TimeSpan.FromMilliseconds(30), Settled = TimeSpan.FromMilliseconds(300);

    private readonly nint _bar;
    private readonly Action<ColorSample[]?> _changed;
    private readonly DispatcherTimer _followUp = new();
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly WindowEvents _events;
    private ColorSample[]? _current;
    private long _sampled;
    private nint _followed;

    public TitleBarTint(nint bar, Action<ColorSample[]?> changed)
    {
        (_bar, _changed) = (bar, changed);
        _followUp.Tick += (_, _) =>
        {
            // Once shortly after an event, then again when animations have finished.
            _followUp.Stop();
            Sample();
            if (_followUp.Interval == Soon) Schedule(Settled);
        };
        _poll.Tick += (_, _) => Sample();
        _events = new WindowEvents(OnWindowChanged);
        Sample();
    }

    public void Dispose()
    {
        _events.Dispose();
        _followUp.Stop();
        _poll.Stop();
    }

    private void OnWindowChanged(nint window, bool always)
    {
        // Ordinary windows move all the time (tooltips, other bars); sampling for them wastes CPU.
        if (!always && window != _followed && !MaximizedWindow.Is(window)) return;

        if (Environment.TickCount64 - _sampled >= ThrottleMs) Sample();
        Schedule(Soon);
    }

    private void Schedule(TimeSpan delay)
    {
        _followUp.Stop();
        _followUp.Interval = delay;
        _followUp.Start();
    }

    private void Sample()
    {
        _sampled = Environment.TickCount64;
        var next = TitleBarColors.Read(_bar, out _followed);
        if (next is null) _poll.Stop();
        else if (!_poll.IsEnabled) _poll.Start();

        if (next is null ? _current is null : _current?.SequenceEqual(next) == true) return;
        _current = next;
        _changed(next);
    }
}
