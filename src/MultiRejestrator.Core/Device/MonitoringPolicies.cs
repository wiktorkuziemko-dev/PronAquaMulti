namespace MultiRejestrator.Core.Device;

/// <summary>
/// Harmonogram monitora sygnału GSM (uwaga 1 do v0.2.0). Włączony: co 5 s ramka REQ_MONITOR_GSM
/// i co 2 s odczyt stanu. Po wyłączeniu przez użytkownika: bez REQ_MONITOR_GSM, odczyt trwa, aż czas do
/// wyłączenia trybu w urządzeniu (Device State Id 16) spadnie do 0.
/// </summary>
public sealed class GsmMonitorSchedule
{
    public static readonly TimeSpan MonitorFrameInterval = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private DateTimeOffset? _lastMonitorFrame;

    /// <summary>Stan przełącznika w programie.</summary>
    public bool IsSwitchedOn { get; private set; }

    /// <summary>Czy program nadal odpytuje urządzenie (włączony albo wygasa po wyłączeniu).</summary>
    public bool IsPolling { get; private set; }

    public void SwitchOn()
    {
        IsSwitchedOn = true;
        IsPolling = true;
        _lastMonitorFrame = null;
    }

    public void SwitchOff() => IsSwitchedOn = false;

    /// <summary>Natychmiastowe zakończenie (np. rozłączenie).</summary>
    public void Abort()
    {
        IsSwitchedOn = false;
        IsPolling = false;
    }

    public bool ShouldSendMonitorFrame(DateTimeOffset now) =>
        IsSwitchedOn && (_lastMonitorFrame is null || now - _lastMonitorFrame >= MonitorFrameInterval);

    public void MonitorFrameSent(DateTimeOffset now) => _lastMonitorFrame = now;

    /// <summary>
    /// Wynik odczytu Id 16. Po wyłączeniu odpytywanie kończy się przy 0.
    /// ZAŁOŻENIE: brak Id 16 w odpowiedzi (starszy firmware) traktowany jak 0.
    /// </summary>
    public void OnRemaining(long? remainingSeconds)
    {
        if (!IsSwitchedOn && (remainingSeconds ?? 0) <= 0)
        {
            IsPolling = false;
        }
    }
}

public enum ReportWatchPhase
{
    /// <summary>Czekanie, aż stan modułu zmieni się z „wyłączony” na inny (maks. 60 s).</summary>
    WaitingForModuleOn,

    /// <summary>Czekanie, aż stan modułu wróci do „wyłączony” (maks. 120 s).</summary>
    WaitingForModuleOff,

    Finished,
}

public enum ReportWatchResult
{
    None,
    Completed,
    ModuleDidNotStart,
    ModuleDidNotStop,
}

/// <summary>
/// „Monitoruj stan” po raporcie na żądanie (uwaga 4 do v0.2.0): odpytywanie co 3 s, koniec gdy moduł
/// włączy się i ponownie wyłączy, albo po 60 s bez włączenia, albo po 120 s od włączenia bez wyłączenia.
/// </summary>
public sealed class ReportStateWatcher
{
    public const long ModuleOff = 1;
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(120);

    private DateTimeOffset _phaseStart;

    public ReportStateWatcher(DateTimeOffset start) => _phaseStart = start;

    public ReportWatchPhase Phase { get; private set; } = ReportWatchPhase.WaitingForModuleOn;

    public ReportWatchResult Result { get; private set; }

    /// <summary>Czas, który upłynął w bieżącej fazie.</summary>
    public TimeSpan Elapsed(DateTimeOffset now) => now - _phaseStart;

    public ReportWatchPhase Update(long? moduleState, DateTimeOffset now)
    {
        switch (Phase)
        {
            case ReportWatchPhase.WaitingForModuleOn:
                if (moduleState is { } s && s != ModuleOff)
                {
                    Phase = ReportWatchPhase.WaitingForModuleOff;
                    _phaseStart = now;
                }
                else if (now - _phaseStart >= StartTimeout)
                {
                    Finish(ReportWatchResult.ModuleDidNotStart);
                }

                break;
            case ReportWatchPhase.WaitingForModuleOff:
                if (moduleState == ModuleOff)
                {
                    Finish(ReportWatchResult.Completed);
                }
                else if (now - _phaseStart >= RunTimeout)
                {
                    Finish(ReportWatchResult.ModuleDidNotStop);
                }

                break;
        }

        return Phase;
    }

    private void Finish(ReportWatchResult result)
    {
        Phase = ReportWatchPhase.Finished;
        Result = result;
    }
}
