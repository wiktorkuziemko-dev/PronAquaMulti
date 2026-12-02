using MultiRejestrator.Core.Device;

namespace MultiRejestrator.Tests;

public class MonitoringPoliciesTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Gsm_monitor_sends_monitor_frame_every_5_seconds_while_switched_on()
    {
        var s = new GsmMonitorSchedule();
        s.SwitchOn();
        Assert.True(s.ShouldSendMonitorFrame(T0));
        s.MonitorFrameSent(T0);
        Assert.False(s.ShouldSendMonitorFrame(T0.AddSeconds(2)));
        Assert.False(s.ShouldSendMonitorFrame(T0.AddSeconds(4)));
        Assert.True(s.ShouldSendMonitorFrame(T0.AddSeconds(5)));
    }

    [Fact]
    public void Gsm_monitor_keeps_polling_after_switch_off_until_remaining_is_zero()
    {
        var s = new GsmMonitorSchedule();
        s.SwitchOn();
        s.OnRemaining(30);
        s.SwitchOff();
        Assert.False(s.ShouldSendMonitorFrame(T0.AddMinutes(1)));
        s.OnRemaining(12);
        Assert.True(s.IsPolling);
        s.OnRemaining(0);
        Assert.False(s.IsPolling);
    }

    [Fact]
    public void Gsm_monitor_does_not_stop_on_zero_while_switched_on()
    {
        var s = new GsmMonitorSchedule();
        s.SwitchOn();
        s.OnRemaining(0);
        Assert.True(s.IsPolling);
    }

    [Fact]
    public void Report_watch_completes_after_module_goes_on_and_off()
    {
        var w = new ReportStateWatcher(T0);
        Assert.Equal(ReportWatchPhase.WaitingForModuleOn, w.Update(1, T0.AddSeconds(3)));
        Assert.Equal(ReportWatchPhase.WaitingForModuleOff, w.Update(2, T0.AddSeconds(6)));
        Assert.Equal(ReportWatchPhase.WaitingForModuleOff, w.Update(3, T0.AddSeconds(9)));
        Assert.Equal(ReportWatchPhase.Finished, w.Update(1, T0.AddSeconds(30)));
        Assert.Equal(ReportWatchResult.Completed, w.Result);
    }

    [Fact]
    public void Report_watch_gives_up_after_60_s_without_module_start()
    {
        var w = new ReportStateWatcher(T0);
        w.Update(1, T0.AddSeconds(57));
        Assert.Equal(ReportWatchPhase.WaitingForModuleOn, w.Phase);
        w.Update(1, T0.AddSeconds(60));
        Assert.Equal(ReportWatchResult.ModuleDidNotStart, w.Result);
    }

    [Fact]
    public void Report_watch_gives_up_120_s_after_module_start_without_stop()
    {
        var w = new ReportStateWatcher(T0);
        w.Update(3, T0.AddSeconds(30)); // włączony po 30 s – 120 s liczone od tej chwili
        w.Update(3, T0.AddSeconds(147));
        Assert.Equal(ReportWatchPhase.WaitingForModuleOff, w.Phase);
        w.Update(3, T0.AddSeconds(150));
        Assert.Equal(ReportWatchResult.ModuleDidNotStop, w.Result);
    }
}
