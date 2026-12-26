using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LankciTweaks.Views;

public partial class MainWindow : Window
{
    private const double CompactBelow = 820;

    public MainWindow()
    {
        InitializeComponent();
        SizeChanged += (_, _) => ApplyLayout();
    }

    private void ApplyLayout()
    {
        var compact = ActualWidth < CompactBelow;
        Tag = compact ? "compact" : null;
        SidebarColumn.Width = new GridLength(compact ? 68 : 220);
        Brand.Visibility = compact ? Visibility.Hidden : Visibility.Visible;
    }

    private void OnPageChanged(object? sender, DataTransferEventArgs e)
    {
        PageHost.ScrollToTop();
        // Skip animation when Windows animations are off or there is no GPU acceleration.
        if (!SystemParameters.ClientAreaAnimation || RenderCapability.Tier >> 16 == 0) return;
        PageContent.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)));
    }
}
