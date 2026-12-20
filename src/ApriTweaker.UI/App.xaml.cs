using System.IO;
using System.Windows;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Engine.Operations;
using ApriTweaker.Engine.Registry;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using ApriTweaker.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Windows.Win32;

namespace ApriTweaker.UI;

public partial class App : Application
{
    private const uint AttachParentProcess = 0xFFFFFFFF;
    private static int _isHandlingDispatcherException;
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        try
        {
            var forcePortable = e.Args.Any(a => string.Equals(a, "--portable", StringComparison.OrdinalIgnoreCase));
            AppDataPaths.Initialize(forcePortable);

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            if (CliOptions.ShouldRunCli(e.Args))
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                if (!Console.IsOutputRedirected)
                {
                    _ = PInvoke.AttachConsole(AttachParentProcess);
                }

                var exitCode = 1;
                try
                {
                    var cli = _serviceProvider.GetRequiredService<CliRunner>();
                    exitCode = await cli.RunArgsAsync(e.Args);
                }
                catch (Exception ex)
                {
                    await Console.Error.WriteLineAsync($"[ApriTweaker CLI Error] {ex.Message}");
                    exitCode = 1;
                }
                await Console.Out.FlushAsync();
                await Console.Error.FlushAsync();
                Shutdown(exitCode);
                return;
            }

            var themeService = _serviceProvider.GetRequiredService<M3ThemeService>();
            themeService.ApplyToApplication(Resources);

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                AppLocalization.Pick(
                    $"Не удалось запустить ApriTweaker:\n{ex.Message}",
                    $"Failed to initialize ApriTweaker:\n{ex.Message}"),
                AppLocalization.Pick("Ошибка запуска ApriTweaker", "ApriTweaker Startup Error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        if (Interlocked.Exchange(ref _isHandlingDispatcherException, 1) != 0)
        {
            return;
        }

        try
        {
            MessageBox.Show(
                AppLocalization.Pick(
                    $"Произошла непредвиденная ошибка:\n{e.Exception.Message}",
                    $"An unexpected error occurred:\n{e.Exception.Message}"),
                "ApriTweaker",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            Volatile.Write(ref _isHandlingDispatcherException, 0);
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IRegistryAccessor, WindowsRegistryAccessor>();
        services.AddSingleton<IServiceAccessor, ServiceAccessor>();
        services.AddSingleton<ICommandRunner, ProcessCommandRunner>();
        services.AddSingleton<IScheduledTaskAccessor, ScheduledTaskAccessor>();
        services.AddSingleton<IBackupStore>(_ => new JsonBackupStore());
        services.AddSingleton<IAuditLogger>(_ => new JsonAuditLogger());
        services.AddSingleton<IDesiredStateStore>(_ => new JsonDesiredStateStore());
        services.AddSingleton<JsonFavoritesStore>(_ => new JsonFavoritesStore());
        services.AddSingleton<IProfileService, JsonProfileService>();
        services.AddSingleton<ITrustedInstallerRunner, WindowsTrustedInstallerRunner>();
        services.AddSingleton<IUpdateCheckService>(_ => new GitHubUpdateCheckService());
        services.AddSingleton<ITweakEngine, TweakEngine>();
        services.AddSingleton<IRestorePointService, RestorePointService>();
        services.AddSingleton<ISystemDiagnosticsService, SystemDiagnosticsService>();
        services.AddSingleton<IComponentRestartService, WindowsComponentRestartService>();
        services.AddSingleton<CliRunner>();
        services.AddSingleton<SystemCleanerService>();
        services.AddSingleton<HostsFileService>();
        services.AddSingleton<EnvironmentPathService>();
        services.AddSingleton<INetworkInspectorService, NetworkInspectorService>();
        services.AddSingleton<IFirewallRuleService, FirewallRuleService>();
        services.AddSingleton<IScheduledTaskInspectorService, ScheduledTaskInspectorService>();
        services.AddSingleton<IDriverStoreService, DriverStoreService>();
        services.AddSingleton<ICrashDiagnosticsService, CrashDiagnosticsService>();
        services.AddSingleton<ISystemRepairService, SystemRepairService>();
        services.AddSingleton<IContextMenuService, ContextMenuService>();
        services.AddSingleton<IDiskAnalyzerService, DiskAnalyzerService>();
        services.AddSingleton<IBatteryHealthService, BatteryHealthService>();
        services.AddSingleton<ISystemInfoService, SystemInfoService>();
        services.AddSingleton<IMsiModeService, MsiModeService>();
        services.AddSingleton<IWindowsThemeService>(sp => new WindowsThemeService(sp.GetRequiredService<IRegistryAccessor>()));
        services.AddSingleton<ISelfUpdateService>(_ => new SelfUpdateService());
        services.AddSingleton<ToolboxServices>();
        services.AddSingleton<IFileDialogService, WpfFileDialogService>();
        services.AddSingleton<M3ThemeService>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
