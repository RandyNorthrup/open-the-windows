// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using OpenTheWindows.App.Navigation;
using OpenTheWindows.App.Services;
using OpenTheWindows.App.Tests.Fakes;
using OpenTheWindows.App.ViewModels;
using OpenTheWindows.App.Views;
using OpenTheWindows.Core.Abstractions;
using OpenTheWindows.Core.Audit;
using OpenTheWindows.Core.Catalog;
using OpenTheWindows.Core.Engine;
using OpenTheWindows.Core.Journal;
using OpenTheWindows.Core.Model;
using OpenTheWindows.Core.Persistence;
using OpenTheWindows.Core.Privacy;
using OpenTheWindows.Core.Startup;
using OpenTheWindows.TestSupport.Fakes;

namespace OpenTheWindows.App.Tests.Views;

/// <summary>
/// Lays out the real window and every page and dialog over sample data, without showing them:
/// a missing resource, a template error or a binding to a property that does not exist fails
/// here instead of leaving a blank spot on the screen. One test, because a process can have one
/// WPF application.
/// </summary>
public sealed class ViewRenderTests
{
    private const double Width = 1240;
    private const double Height = 820;

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);
    private static readonly DateTimeOffset At = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly OperatingSystemFacts Facts = FakeOperatingSystemInfo.Windows11Pro24H2();
    private static readonly TweakCatalog Catalog = CatalogLoader.LoadBuiltIn().Catalog!;

    [Fact]
    public async Task Every_page_and_dialog_renders_without_binding_or_resource_faults()
    {
        TaskScheduler ui = await StartUiThreadAsync().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        List<string> faults = await Task.Factory
            .StartNew(RenderEverything, TestContext.Current.CancellationToken, TaskCreationOptions.None, ui)
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.Empty(faults);
    }

    // WPF needs a single-threaded apartment with a running dispatcher; the scheduler queues work onto it.
    private static Task<TaskScheduler> StartUiThreadAsync()
    {
        TaskCompletionSource<TaskScheduler> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            ready.SetResult(TaskScheduler.FromCurrentSynchronizationContext());
            Dispatcher.Run();
        })
        {
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task;
    }

    private static List<string> RenderEverything()
    {
        using var listener = BindingFaultListener.Attach();
        Application app = new() { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (string dictionary in new[] { "Controls", "BrandArt" })
        {
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/OpenTheWindows;component/Resources/{dictionary}.xaml") });
        }

        app.ThemeMode = ThemeMode.Light;
        using ServiceProvider services = SampleServices();
        MainWindow window = services.GetRequiredService<MainWindow>();
        var shell = (MainWindowViewModel)window.DataContext;
        FrameworkElement content = Detach(window);

        foreach (NavigationItem page in ShellNavigation.Pages)
        {
            int before = listener.Faults.Count;
            shell.SelectedItem = page;
            Fill(shell.CurrentPage);
            LayOut(content);
            Assert.True(CountText(content) > 0, page.Key);
            for (int i = before; i < listener.Faults.Count; i++)
            {
                listener.Faults[i] = page.Key + ": " + listener.Faults[i];
            }
        }

        RenderDialogs(services);
        return listener.Faults;
    }

    private static void RenderDialogs(IServiceProvider services)
    {
        ApplyFlowViewModel flow = services.GetRequiredService<ApplyFlowViewModel>();
        FrameworkElement dialog = Detach(new ApplyDialog { DataContext = flow });
        _ = flow.StartAsync("Privacy", [Catalog.Entries[0]], new ApplyOptions(false, true, false, true, true, "test", false));
        LayOut(dialog);
        Assert.Equal(ApplyFlowStage.Preview, flow.Stage);
        flow.ApplyCommand.Execute(null);
        LayOut(dialog);
        Assert.Equal(ApplyFlowStage.Completed, flow.Stage);

        LayOut(Detach(new TypedConfirmationDialog("Confirm", "message", "a.b.one")));
    }

    // Runs each page's own command, so its lists and charts have something to draw.
    private static void Fill(object? page)
    {
        switch (page)
        {
            case DashboardViewModel dashboard:
                dashboard.CheckCommand.Execute(null);
                dashboard.RefreshScoresCommand.Execute(null);
                break;
            case CategoryPageViewModel category:
                category.Level = Level.Balanced;
                category.SelectedItem = category.Items.First(i => i.HasSideEffects);
                break;
            case UpdatesViewModel updates:
                updates.RefreshCommand.Execute(null);
                break;
            case StartupViewModel startup:
                startup.SelectedApp = startup.Apps[0];
                startup.CompareCommand.Execute(null);
                break;
            case ProfilesViewModel profiles:
                profiles.SelectedProfile = profiles.Profiles[0];
                break;
            case HistoryViewModel history:
                history.SelectedRun = history.Runs[0];
                break;
            default:
                break;
        }
    }

    private static ServiceProvider SampleServices()
    {
        TweakDefinition entry = Catalog.Entries[0];
        var run = Guid.NewGuid();
        FakeApplyCoordinator coordinator = new()
        {
            ScanToReturn = new ScanReport(At, Facts, "test", [.. Catalog.Entries.Select((e, i) => new TweakObservation(e.Id, i % 2 == 0 ? ComplianceState.Compliant : ComplianceState.Drift, e.Risk, []))]),
            PlanToReturn = new PlanResult("test", [new PlannedEntry(entry.Id, PlanDisposition.Apply, entry.Risk, entry.Requires, [new PlannedAction("Registry", "value = 1", ComplianceState.Drift)], "note")], []),
            ResultToReturn = TestResults.ApplyResult(RunState.Completed, TestResults.Outcome(entry.Id.Value, ApplyState.Applied, "note")),
            HistoryToReturn = [new JournalSummary(run, At, "GUI Privacy", RunState.Completed, 1, null)],
        };
        coordinator.Runs[run] = TestResults.Record(run, (entry.Id.Value, ApplyState.Applied));

        FakeAuditCoordinator audit = new()
        {
            Baselines = [BaselineLoader.LoadBuiltIn().Baselines[0]],
            Health = [new HealthCheckResult(HealthCheckIds.Tpm, "TPM", HealthStatus.Pass, "ready", null), new HealthCheckResult(HealthCheckIds.Rdp, "RDP", HealthStatus.Warn, "on", null)],
            OnAudit = baseline => new AuditReport(baseline.Id, baseline.Title, At, Facts, 50, AuditSummary.From([]), []),
        };

        FakeActivityCoordinator activity = new();
        activity.Apps.Add(new StartupApp(StartupLocation.UserRun, "Chat", "chat.exe", true));
        activity.Uses.Add(new CapabilityUse(CapabilityAccessService.Webcam, "Camera_x", false, true, At, null));
        activity.Comparison = new PersistenceComparison(new PersistenceSnapshot(1, At, []), [new PersistenceChange(null, new PersistenceItem(PersistenceKind.Service, "Svc", "x.exe"))]);

        IServiceCollection services = DesktopApp.ConfigureServices(new ServiceCollection());
        services.AddSingleton<IOperatingSystemInfo>(new FakeOperatingSystemInfo(Facts));
        services.AddSingleton<IElevationContext>(new FakeElevationContext(isElevated: true));
        services.AddSingleton<IApplyCoordinator>(coordinator);
        services.AddSingleton<IAuditCoordinator>(audit);
        services.AddSingleton<IActivityCoordinator>(activity);
        services.AddSingleton<IUpdateCoordinator>(new FakeUpdateCoordinator());
        services.AddSingleton<IDialogService>(new FakeDialogService { ConfirmResult = true, ConfirmTypedResult = true });
        services.AddSingleton(new AppSettings());
        return services.BuildServiceProvider();
    }

    // Takes a window's content out of it, so it can be laid out without putting a window on the screen.
    private static ContentControl Detach(Window window)
    {
        var content = (FrameworkElement)window.Content;
        object? dataContext = window.DataContext;
        window.Content = null;
        return new ContentControl { Content = content, DataContext = dataContext, Resources = window.Resources };
    }

    private static void LayOut(FrameworkElement element)
    {
        element.Measure(new Size(Width, Height));
        element.Arrange(new Rect(0, 0, Width, Height));
        element.UpdateLayout();

        // Bindings and list containers finish at lower dispatcher priorities.
        DispatcherFrame frame = new();
        DispatcherTimer idle = new(TimeSpan.Zero, DispatcherPriority.ApplicationIdle, (_, _) => frame.Continue = false, element.Dispatcher);
        idle.Start();
        Dispatcher.PushFrame(frame);
        idle.Stop();
        element.UpdateLayout();
    }

    private static int CountText(DependencyObject element)
    {
        int count = element is TextBlock { Text.Length: > 0 } ? 1 : 0;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            count += CountText(VisualTreeHelper.GetChild(element, i));
        }

        return count;
    }
}
