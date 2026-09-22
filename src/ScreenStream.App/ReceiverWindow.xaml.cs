using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using ScreenStream.Common;

namespace ScreenStream.App;

public partial class ReceiverWindow : Window
{
    public ReceiverWindow()
    {
        InitializeComponent();
        KeyDown += OnKeyDown;
    }

    public bool ShowStatsOverlay
    {
        get => StatsBorder.Visibility == Visibility.Visible;
        set => StatsBorder.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    public void DisplayFrame(ReceivedVideoFrame frame)
    {
        using var stream = new MemoryStream(frame.Payload);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        ViewerImage.Source = image;
    }

    public void UpdateStats(string text)
    {
        StatsTextBlock.Text = text;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            WindowState = WindowState.Normal;
        }
    }
}
