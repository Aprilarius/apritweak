using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using ApriTweaker.UI.Theme;
using ApriTweaker.UI.ViewModels;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;

namespace ApriTweaker.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly M3ThemeService _themeService;
    private IInputElement? _previousFocusedElement;

    public MainWindow(MainViewModel viewModel, M3ThemeService themeService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _themeService = themeService;
        DataContext = _viewModel;

        SourceInitialized += OnSourceInitialized;
        _themeService.PaletteChanged += OnPaletteChanged;
        Loaded += OnLoaded;
        Closed += OnClosed;
        PreviewKeyDown += OnMainWindowPreviewKeyDown;
        PresetPreviewModal.IsVisibleChanged += OnModalIsVisibleChanged;
        RiskConfirmModal.IsVisibleChanged += OnModalIsVisibleChanged;
    }

    private void OnSourceInitialized(object? sender, EventArgs e) =>
        ApplyWindowCornerAndDwm(_themeService.CurrentPalette.IsDark);

    private void OnPaletteChanged(MaterialThemePalette palette) =>
        ApplyWindowCornerAndDwm(palette.IsDark);

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.InitializeAsync();
        }
        catch
        {
            // InitializeAsync surfaces errors safely inside MainViewModel.
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Closed -= OnClosed;
        _themeService.PaletteChanged -= OnPaletteChanged;
        SourceInitialized -= OnSourceInitialized;
        Loaded -= OnLoaded;
        PreviewKeyDown -= OnMainWindowPreviewKeyDown;
        PresetPreviewModal.IsVisibleChanged -= OnModalIsVisibleChanged;
        RiskConfirmModal.IsVisibleChanged -= OnModalIsVisibleChanged;
        _viewModel.Cleanup();
    }

    private void OnModalIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _previousFocusedElement ??= Keyboard.FocusedElement;
            var target = ReferenceEquals(sender, RiskConfirmModal)
                ? RiskConfirmCancelButton
                : PresetPreviewCancelButton;
            Dispatcher.BeginInvoke(() => target.Focus(), System.Windows.Threading.DispatcherPriority.Input);
        }
        else if (!_viewModel.IsPresetPreviewOpen && !_viewModel.IsRiskConfirmOpen)
        {
            var restore = _previousFocusedElement;
            _previousFocusedElement = null;
            if (restore is not null)
            {
                Dispatcher.BeginInvoke(() => Keyboard.Focus(restore), System.Windows.Threading.DispatcherPriority.Input);
            }
        }
    }

    private void OnMainWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (!_viewModel.IsRiskConfirmOpen && !_viewModel.IsPresetPreviewOpen)
            {
                SearchInput.Focus();
                SearchInput.SelectAll();
            }
            e.Handled = true;
        }
        else if (e.Key == Key.F5)
        {
            if (!_viewModel.IsRiskConfirmOpen && !_viewModel.IsPresetPreviewOpen)
            {
                _viewModel.RefreshAllStatesCommand.Execute(null);
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (_viewModel.IsRiskConfirmOpen)
            {
                _viewModel.CancelRiskConfirmCommand.Execute(null);
                e.Handled = true;
            }
            else if (_viewModel.IsPresetPreviewOpen)
            {
                _viewModel.CancelPresetPreviewCommand.Execute(null);
                e.Handled = true;
            }
            else if (!string.IsNullOrEmpty(_viewModel.SearchQuery))
            {
                _viewModel.ClearSearchCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void MinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeRestoreClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseClick(object sender, RoutedEventArgs e) => Close();

    private unsafe void ApplyWindowCornerAndDwm(bool isDark)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        int dark = isDark ? 1 : 0;
        PInvoke.DwmSetWindowAttribute(
            new HWND(hwnd),
            DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE,
            &dark,
            sizeof(int));

        int cornerPref = 2; // DWMWCP_ROUND
        PInvoke.DwmSetWindowAttribute(
            new HWND(hwnd),
            DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE,
            &cornerPref,
            sizeof(int));
    }
}
