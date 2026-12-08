using Windows.Media.Control;

namespace Hatch.Services;

internal sealed partial class MediaPlaybackMonitor : IDisposable
{
    private readonly Action<bool> _changed;
    private readonly List<GlobalSystemMediaTransportControlsSession> _sessions = [];
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private bool _disposed;
    private bool _playing;

    public MediaPlaybackMonitor(Action<bool> changed) => _changed = changed;

    public async void Start()
    {
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            if (_disposed) return;
            _manager = manager;
            manager.SessionsChanged += OnSessionsChanged;
            Refresh();
        }
        catch (Exception)
        {
            // No media session service available: Hatch simply never enters the listening state.
        }
    }

    private void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args) => Refresh();

    private void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args) => Refresh();

    private void Refresh()
    {
        lock (_sessions)
        {
            if (_disposed || _manager is null) return;
            foreach (var session in _sessions) session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            _sessions.Clear();
            _sessions.AddRange(_manager.GetSessions());
            foreach (var session in _sessions) session.PlaybackInfoChanged += OnPlaybackInfoChanged;
            var playing = _sessions.Any(s => s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
            if (playing == _playing) return;
            _playing = playing;
            _changed(playing);
        }
    }

    public void Dispose()
    {
        lock (_sessions)
        {
            _disposed = true;
            if (_manager is not null) _manager.SessionsChanged -= OnSessionsChanged;
            foreach (var session in _sessions) session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            _sessions.Clear();
        }
    }
}
