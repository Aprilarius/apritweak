using System.Windows.Controls;

namespace ApriTweaker.UI.Views;

public partial class DashboardView : UserControl { public DashboardView() => InitializeComponent(); }
public partial class TweaksView : UserControl { public TweaksView() => InitializeComponent(); }
public partial class DebloatView : UserControl { public DebloatView() => InitializeComponent(); }
public partial class NetworkDnsView : UserControl { public NetworkDnsView() => InitializeComponent(); }
public partial class ToolboxView : UserControl
{
    public ToolboxView() => InitializeComponent();

    private void ConsoleTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox tb) tb.ScrollToEnd();
    }
}
public partial class BackupsHistoryView : UserControl { public BackupsHistoryView() => InitializeComponent(); }
public partial class AppearanceView : UserControl { public AppearanceView() => InitializeComponent(); }
public partial class WindowsThemesView : UserControl { public WindowsThemesView() => InitializeComponent(); }
public partial class FlbTweaksView : UserControl { public FlbTweaksView() => InitializeComponent(); }
public partial class SystemInfoView : UserControl { public SystemInfoView() => InitializeComponent(); }
