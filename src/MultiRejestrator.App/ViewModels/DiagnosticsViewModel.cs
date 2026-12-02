using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MultiRejestrator.Core.Device;
using MultiRejestrator.Core.Parameters;

namespace MultiRejestrator.App.ViewModels;

public sealed record InfoRow(string Label, string Value, bool Monospace = false);

/// <summary>Edytowalny licznik (Measure Counters / Device Counters, Protokół rev3892 1.2.12–1.2.13).</summary>
public sealed partial class CounterViewModel : ObservableObject
{
    public CounterViewModel(ParameterDefinition definition, string label)
    {
        Definition = definition;
        Label = label;
    }

    public ParameterDefinition Definition { get; }

    public string Label { get; }

    public string Unit => Definition.Unit;

    public string IdText => $"Id {Definition.Id}";

    /// <summary>Wartość odczytana z urządzenia.</summary>
    public string Original { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Error), nameof(HasError), nameof(IsChanged))]
    public partial string Value { get; set; } = string.Empty;

    public string? Error => Value.Length == 0 ? null : ParameterCodec.Validate(Definition, Value);

    public bool HasError => Error is not null;

    public bool IsChanged => Original.Length > 0 && Value != Original;

    public void Load(string value)
    {
        Original = value;
        Value = value;
        OnPropertyChanged(nameof(IsChanged));
    }
}

/// <summary>Diagnostyka (pkt 12 Założeń): stan urządzenia, liczniki, zegar, monitor sygnału GSM, raport na żądanie.</summary>
public sealed partial class DiagnosticsViewModel : PageViewModel
{
    private static readonly ushort[] ModemIds = [DeviceStateIds.GsmState, DeviceStateIds.SignalLevel, DeviceStateIds.GsmErrorCode, DeviceStateIds.Band, DeviceStateIds.CellId, DeviceStateIds.Iccid, DeviceStateIds.Imsi, DeviceStateIds.Imei];
    private static readonly ushort[] DeviceIds = [DeviceStateIds.PowerSource, DeviceStateIds.BatteryVoltage, DeviceStateIds.RegulatedVoltage, DeviceStateIds.Temperature, DeviceStateIds.Tamper, DeviceStateIds.TimeSinceReset, DeviceStateIds.ResetReason];

    private readonly MainViewModel _main;
    private readonly GsmMonitorSchedule _monitor = new();
    private bool _monitorLoopRunning;
    private bool _reportWatchRunning;
    private IReadOnlyDictionary<ushort, string> _state = new Dictionary<ushort, string>();

    public DiagnosticsViewModel(MainViewModel main)
    {
        _main = main;
        var channel = 0;
        foreach (var p in ParameterCatalog.MeasureCounters.All)
        {
            PulseCounters.Add(new CounterViewModel(p, $"Kanał {++channel}"));
        }

        foreach (var p in ParameterCatalog.DeviceCounters.All)
        {
            DeviceCounters.Add(new CounterViewModel(p, p.Name.Replace("Licznik ", string.Empty, StringComparison.Ordinal) is var n ? char.ToUpper(n[0], CultureInfo.CurrentCulture) + n[1..] : p.Name));
        }

        UpdateRows();
    }

    public override string Title => "Diagnostyka";

    public ObservableCollection<InfoRow> ModemRows { get; } = new();

    public ObservableCollection<InfoRow> DeviceRows { get; } = new();

    public ObservableCollection<double> SignalHistory { get; } = new();

    public ObservableCollection<CounterViewModel> PulseCounters { get; } = new();

    public ObservableCollection<CounterViewModel> DeviceCounters { get; } = new();

    [ObservableProperty]
    public partial string PcTime { get; set; } = "—";

    [ObservableProperty]
    public partial string DeviceTime { get; set; } = "—";

    [ObservableProperty]
    public partial string ClockDifference { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ReportDelay { get; set; } = "0";

    /// <summary>Przełącznik „Monitorowanie sygnału GSM (co 2 s)” (uwaga 1 do v0.2.0).</summary>
    [ObservableProperty]
    public partial bool IsMonitoring { get; set; }

    /// <summary>Odpytywanie trwa – włączone albo wygasa po wyłączeniu (aż Id 16 = 0).</summary>
    [ObservableProperty]
    public partial bool IsMonitorPolling { get; set; }

    [ObservableProperty]
    public partial string MonitorSignal { get; set; } = "—";

    [ObservableProperty]
    public partial string MonitorState { get; set; } = "—";

    [ObservableProperty]
    public partial string MonitorRemaining { get; set; } = "—";

    [ObservableProperty]
    public partial string MonitorText { get; set; } = "Włącz przełącznik, aby odpytywać urządzenie co 2 s.";

    /// <summary>„Monitoruj stan” przy „Wyślij raport” (uwaga 4 do v0.2.0).</summary>
    [ObservableProperty]
    public partial bool WatchAfterReport { get; set; }

    [ObservableProperty]
    public partial bool IsReportWatching { get; set; }

    [ObservableProperty]
    public partial string ReportWatchText { get; set; } = string.Empty;

    /// <summary>Urządzenie jest odpytywane w tle – program wstrzymuje wtedy HELLO.</summary>
    public bool IsBackgroundPolling => IsMonitorPolling || IsReportWatching;

    [ObservableProperty]
    public partial string LastRefresh { get; set; } = "Dane nie zostały jeszcze pobrane.";

    [ObservableProperty]
    public partial bool CountersLoaded { get; set; }

    public bool CanUseDevice => _main.IsConnected && !_main.IsBusy;

    public bool CanWriteCounters => CanUseDevice && CountersLoaded;

    partial void OnCountersLoadedChanged(bool value) => OnPropertyChanged(nameof(CanWriteCounters));

    partial void OnIsMonitorPollingChanged(bool value) => OnPropertyChanged(nameof(IsBackgroundPolling));

    partial void OnIsReportWatchingChanged(bool value) => OnPropertyChanged(nameof(IsBackgroundPolling));

    public void NotifyConnectionChanged()
    {
        OnPropertyChanged(nameof(CanUseDevice));
        OnPropertyChanged(nameof(CanWriteCounters));
        if (!_main.IsConnected)
        {
            StopMonitor();
        }
    }

    /// <summary>„Pobierz stan” (uwaga 4): stan urządzenia i liczniki.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        await _main.RunDeviceAsync("Pobieranie stanu urządzenia", async (session, ct) =>
        {
            _state = await session.ReadDeviceStateAsync(ct);
            var pulse = await session.ReadMeasureCountersAsync(ct);
            var device = await session.ReadDeviceCountersAsync(ct);
            foreach (var c in PulseCounters)
            {
                c.Load(pulse.GetValueOrDefault(c.Definition.Id, string.Empty));
            }

            foreach (var c in DeviceCounters)
            {
                c.Load(device.GetValueOrDefault(c.Definition.Id, string.Empty));
            }

            CountersLoaded = true;
            LastRefresh = $"Stan pobrano {DateTime.Now:HH:mm:ss}.";
            UpdateRows();
        });
    }

    /// <summary>„Odczytaj z urządzenia” (uwaga 3a): czas urządzenia i komputera.</summary>
    [RelayCommand]
    private Task ReadClockAsync() =>
        _main.RunDeviceAsync("Odczyt zegara", async (session, ct) => ShowClock(await session.GetTimeAsync(ct)));

    /// <summary>„Ustaw wg komputera” (uwaga 3b): wysyła czas komputera, potem odczytuje oba czasy.</summary>
    [RelayCommand]
    private Task SetClockFromPcAsync() =>
        _main.RunDeviceAsync("Ustawianie zegara", async (session, ct) =>
        {
            await session.SetTimeAsync(DateTimeOffset.UtcNow, ct);
            ShowClock(await session.GetTimeAsync(ct));
            _main.ShowToast("Ustawiono zegar urządzenia według czasu komputera.");
        });

    private void ShowClock(DateTimeOffset device)
    {
        var pc = DateTimeOffset.Now;
        PcTime = pc.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
        DeviceTime = device.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
        var s = (long)Math.Round((device - pc).TotalSeconds);
        ClockDifference = s == 0 ? "Zegary są zgodne." : $"Różnica: {(s > 0 ? "+" : "−")}{Math.Abs(s)} s (urządzenie względem komputera).";
    }

    [RelayCommand]
    private Task WritePulseCountersAsync() => WriteCountersAsync(PulseCounters, "liczników impulsów", (s, v, ct) => s.WriteMeasureCountersAsync(v, ct));

    [RelayCommand]
    private Task WriteDeviceCountersAsync() => WriteCountersAsync(DeviceCounters, "liczników urządzenia", (s, v, ct) => s.WriteDeviceCountersAsync(v, ct));

    [RelayCommand]
    private void ZeroDeviceCounters()
    {
        foreach (var c in DeviceCounters)
        {
            c.Value = "0";
        }
    }

    [RelayCommand]
    private void RevertCounters()
    {
        foreach (var c in PulseCounters.Concat(DeviceCounters))
        {
            c.Value = c.Original;
        }
    }

    /// <summary>Zapis zmienionych liczników po potwierdzeniu (pkt 9, 15 Założeń).</summary>
    private async Task WriteCountersAsync(IEnumerable<CounterViewModel> counters, string what,
        Func<Core.Device.DeviceSession, IReadOnlyDictionary<ushort, string>, CancellationToken, Task> write)
    {
        var list = counters.ToList();
        if (list.FirstOrDefault(c => c.HasError) is { } bad)
        {
            _main.ShowToast($"{bad.Label}: {bad.Error}");
            return;
        }

        var changed = list.Where(c => c.IsChanged).ToList();
        if (changed.Count == 0)
        {
            _main.ShowToast("Nie zmieniono żadnego licznika.");
            return;
        }

        var text = string.Join("\n", changed.Select(c => $"• {c.Label}: {c.Original} → {c.Value}"));
        if (!await _main.ConfirmAsync($"Zapisać zmiany {what} w urządzeniu {_main.DeviceSerial}?", text, "Zapisz w urządzeniu"))
        {
            return;
        }

        var values = changed.ToDictionary(c => c.Definition.Id, c => c.Value);
        if (await _main.RunDeviceAsync($"Zapis {what}", (s, ct) => write(s, values, ct)))
        {
            foreach (var c in changed)
            {
                c.Load(c.Value);
            }

            _main.ShowToast($"Zapisano zmiany {what} ({changed.Count}).");
        }
    }

    [RelayCommand]
    private async Task RequestReportAsync()
    {
        if (!ushort.TryParse(ReportDelay, out var delay))
        {
            _main.ShowToast("Opóźnienie raportu: liczba sekund 0–65535.");
            return;
        }

        var sent = await _main.RunDeviceAsync("Raport na żądanie", async (session, ct) =>
        {
            var id = await session.RequestReportAsync(delay, ct);
            _main.ShowToast($"Urządzenie przyjęło żądanie raportu (ID raportu {id}, opóźnienie {delay} s).");
        });

        if (sent && WatchAfterReport && !_reportWatchRunning)
        {
            await WatchReportAsync();
        }
    }

    /// <summary>
    /// Po raporcie na żądanie: co 3 s stan modułu i poziom sygnału, podgląd w „Moduł komórkowy”.
    /// Koniec wg <see cref="ReportStateWatcher"/>; potem pole „Monitoruj stan” jest odznaczane (uwaga 4).
    /// </summary>
    private async Task WatchReportAsync()
    {
        _reportWatchRunning = true;
        IsReportWatching = true;
        var watcher = new ReportStateWatcher(DateTimeOffset.Now);
        try
        {
            while (_main.IsConnected)
            {
                GsmStatus? status = null;
                if (!await _main.RunDeviceAsync("Monitorowanie stanu po raporcie", async (session, ct) => status = await session.ReadGsmStatusAsync(false, ct), quiet: true))
                {
                    break;
                }

                ShowLiveStatus(status!);
                var now = DateTimeOffset.Now;
                var phase = watcher.Update(status!.State, now);
                if (phase == ReportWatchPhase.Finished)
                {
                    break;
                }

                var left = (phase == ReportWatchPhase.WaitingForModuleOn ? ReportStateWatcher.StartTimeout : ReportStateWatcher.RunTimeout) - watcher.Elapsed(now);
                ReportWatchText = phase == ReportWatchPhase.WaitingForModuleOn
                    ? $"Czekam na włączenie modułu GSM (jeszcze maks. {Math.Max(0, (int)left.TotalSeconds)} s)…"
                    : $"Moduł pracuje – czekam na jego wyłączenie (jeszcze maks. {Math.Max(0, (int)left.TotalSeconds)} s)…";
                await Task.Delay(ReportStateWatcher.PollInterval);
            }
        }
        finally
        {
            ReportWatchText = watcher.Result switch
            {
                ReportWatchResult.Completed => $"Raport wysłany – moduł włączył się i wyłączył ({DateTime.Now:HH:mm:ss}).",
                ReportWatchResult.ModuleDidNotStart => "Moduł nie włączył się w ciągu 60 s – zakończono monitorowanie stanu.",
                ReportWatchResult.ModuleDidNotStop => "Moduł nie wyłączył się w ciągu 120 s – zakończono monitorowanie stanu.",
                _ => "Monitorowanie stanu przerwane.",
            };
            WatchAfterReport = false;
            IsReportWatching = false;
            _reportWatchRunning = false;
        }
    }

    partial void OnIsMonitoringChanged(bool value)
    {
        if (value)
        {
            if (!_main.IsConnected)
            {
                IsMonitoring = false;
                return;
            }

            _monitor.SwitchOn();
            if (!_monitorLoopRunning)
            {
                _ = MonitorLoopAsync();
            }
        }
        else
        {
            _monitor.SwitchOff();
        }
    }

    /// <summary>
    /// Monitor sygnału GSM (uwaga 1 do v0.2.0): przy włączonym przełączniku co 5 s REQ_MONITOR_GSM,
    /// co 2 s REQ_DEVICE_STATE (Id 1, 3, 16). Po wyłączeniu odpytywanie trwa, aż Id 16 = 0.
    /// </summary>
    private async Task MonitorLoopAsync()
    {
        _monitorLoopRunning = true;
        IsMonitorPolling = true;
        SignalHistory.Clear();
        try
        {
            while (_monitor.IsPolling && _main.IsConnected)
            {
                GsmStatus? status = null;
                var ok = await _main.RunDeviceAsync("Monitor sygnału GSM", async (session, ct) =>
                {
                    var now = DateTimeOffset.Now;
                    if (_monitor.ShouldSendMonitorFrame(now))
                    {
                        await session.StartGsmMonitorAsync(ct);
                        _monitor.MonitorFrameSent(now);
                    }

                    status = await session.ReadGsmStatusAsync(true, ct);
                }, quiet: true);

                if (!ok)
                {
                    break;
                }

                ShowLiveStatus(status!);
                MonitorRemaining = status!.MonitorRemaining is { } r ? $"{r} s" : "—";
                _monitor.OnRemaining(status.MonitorRemaining);
                MonitorText = _monitor.IsSwitchedOn
                    ? $"Włączone – odczyt {DateTime.Now:HH:mm:ss}."
                    : _monitor.IsPolling ? "Wyłączone – odpytywanie do końca trybu Monitor GSM w urządzeniu." : "Tryb Monitor GSM w urządzeniu zakończony.";
                if (!_monitor.IsPolling)
                {
                    break;
                }

                await Task.Delay(GsmMonitorSchedule.PollInterval);
            }
        }
        finally
        {
            _monitorLoopRunning = false;
            IsMonitorPolling = false;
            if (!_main.IsConnected)
            {
                _monitor.Abort();
                MonitorText = "Monitorowanie przerwane – brak połączenia.";
            }

            if (IsMonitoring && !_monitor.IsSwitchedOn)
            {
                IsMonitoring = false;
            }
        }
    }

    /// <summary>Bieżący poziom sygnału i stan modułu w karcie „Moduł komórkowy”.</summary>
    private void ShowLiveStatus(GsmStatus status)
    {
        var stateDef = ParameterCatalog.DeviceState[DeviceStateIds.GsmState];
        var signalDef = ParameterCatalog.DeviceState[DeviceStateIds.SignalLevel];
        MonitorSignal = status.SignalLevel is { } sig ? $"{sig} CSQ" : "—";
        MonitorState = status.State is { } st ? stateDef.OptionLabel(st) : "—";
        ReplaceRow(ModemRows, signalDef.Name, MonitorSignal);
        ReplaceRow(ModemRows, stateDef.Name, MonitorState);
        SignalHistory.Add(Math.Clamp(status.SignalLevel ?? 0, 0, 31) / 31.0 * 60 + 2);
        while (SignalHistory.Count > 60)
        {
            SignalHistory.RemoveAt(0);
        }
    }

    private static void ReplaceRow(ObservableCollection<InfoRow> rows, string label, string value)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Label == label)
            {
                rows[i] = rows[i] with { Value = value };
            }
        }
    }

    private void StopMonitor()
    {
        _monitor.Abort();
        if (IsMonitoring)
        {
            IsMonitoring = false;
        }
    }

    private void UpdateRows()
    {
        Fill(ModemRows, ModemIds);
        Fill(DeviceRows, DeviceIds);
    }

    private void Fill(ObservableCollection<InfoRow> rows, ushort[] ids)
    {
        rows.Clear();
        foreach (var id in ids)
        {
            var def = ParameterCatalog.DeviceState[id];
            var value = _state.TryGetValue(id, out var v) ? ParameterCodec.Format(def, v) : "—";
            rows.Add(new InfoRow(def.Name, value, def.DataType == DataType.Ascii));
        }
    }
}
