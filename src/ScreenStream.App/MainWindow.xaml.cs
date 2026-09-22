using System.IO;
using System.Windows;
using ScreenStream.Common;
using ScreenStream.Core.Settings;
using ScreenStream.Core.Streaming;
using ScreenStream.Windows;

namespace ScreenStream.App;

public partial class MainWindow : Window
{
    private readonly FileSettingsRepository _settingsRepository;
    private readonly GdiScreenCaptureSource _captureSource = new();
    private readonly JpegVideoEncoder _encoder = new();
    private readonly SystemMetricsProvider _metricsProvider = new();
    private SenderSession? _senderSession;
    private ReceiverSession? _receiverSession;
    private ReceiverWindow? _receiverWindow;
    private AppSettings _settings = new();

    public MainWindow()
    {
        InitializeComponent();
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScreenStream", "settings.json");
        _settingsRepository = new FileSettingsRepository(appData);
        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _settings = await _settingsRepository.LoadAsync();
        Width = _settings.WindowWidth;
        Height = _settings.WindowHeight;
        LocalIpText.Text = NetworkUtilities.GetPrimaryIPv4Address();
        PortTextBox.Text = _settings.ControlPort.ToString();
        SenderIpTextBox.Text = _settings.LastSenderIp;
        ShowOverlayCheckBox.IsChecked = _settings.ShowStatsOverlay;

        ResolutionComboBox.ItemsSource = Enum.GetValues<ResolutionPreset>();
        ResolutionComboBox.SelectedItem = _settings.Resolution;
        FpsComboBox.ItemsSource = new[] { 30, 60 };
        FpsComboBox.SelectedItem = _settings.FramesPerSecond;
        CodecComboBox.ItemsSource = Enum.GetValues<VideoCodec>();
        CodecComboBox.SelectedItem = _settings.Codec;
        BitrateSlider.Value = _settings.BitrateMbps;
        BitrateValueText.Text = $"{_settings.BitrateMbps} Mbps";

        MonitorComboBox.ItemsSource = await _captureSource.GetMonitorsAsync();
        MonitorComboBox.SelectedItem = MonitorComboBox.Items.Cast<MonitorInfo>().FirstOrDefault(x => x.Id == _settings.LastMonitorId)
            ?? MonitorComboBox.Items.Cast<MonitorInfo>().FirstOrDefault();
        ReceiverStatusText.Text = "Disconnected";
        SenderStatsText.Text = "Idle";
        ReceiverStatsText.Text = "Idle";
    }

    private void OnBitrateChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        => BitrateValueText.Text = $"{(int)BitrateSlider.Value} Mbps";

    private void OnShowSender(object sender, RoutedEventArgs e)
    {
        SendModeButton.IsEnabled = false;
        ReceiveModeButton.IsEnabled = true;
    }

    private void OnShowReceiver(object sender, RoutedEventArgs e)
    {
        SendModeButton.IsEnabled = true;
        ReceiveModeButton.IsEnabled = false;
    }

    private async void OnStartStreaming(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = BuildProfile();
            _senderSession = new SenderSession(_captureSource, _encoder, int.Parse(PortTextBox.Text), _metricsProvider);
            _senderSession.StatisticsChanged += (_, stats) => Dispatcher.Invoke(() => SenderStatsText.Text = FormatStats(stats));
            _senderSession.StatusChanged += (_, status) => Dispatcher.Invoke(() => SenderStatsText.Text = status + Environment.NewLine + SenderStatsText.Text);
            await _senderSession.StartAsync(profile);
            StartStreamingButton.IsEnabled = false;
            StopStreamingButton.IsEnabled = true;
            await PersistSettingsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Unable to start streaming", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnStopStreaming(object sender, RoutedEventArgs e)
    {
        if (_senderSession is not null)
        {
            await _senderSession.StopAsync();
            await _senderSession.DisposeAsync();
            _senderSession = null;
        }

        StartStreamingButton.IsEnabled = true;
        StopStreamingButton.IsEnabled = false;
    }

    private async void OnConnect(object sender, RoutedEventArgs e)
    {
        try
        {
            _receiverSession = new ReceiverSession(_metricsProvider);
            _receiverWindow = new ReceiverWindow { ShowStatsOverlay = ShowOverlayCheckBox.IsChecked == true };
            _receiverSession.FrameReceived += (_, frame) => Dispatcher.Invoke(() => _receiverWindow?.DisplayFrame(frame));
            _receiverSession.StatisticsChanged += (_, stats) => Dispatcher.Invoke(() =>
            {
                var text = FormatStats(stats);
                ReceiverStatsText.Text = text;
                _receiverWindow?.UpdateStats(text);
            });
            _receiverSession.StatusChanged += (_, status) => Dispatcher.Invoke(() => ReceiverStatusText.Text = status);
            _receiverWindow.Show();
            await _receiverSession.ConnectAsync(SenderIpTextBox.Text.Trim(), int.Parse(PortTextBox.Text), BuildProfile());
            ConnectButton.IsEnabled = false;
            DisconnectButton.IsEnabled = true;
            PreviewPlaceholderText.Visibility = Visibility.Collapsed;
            await PersistSettingsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Unable to connect", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnDisconnect(object sender, RoutedEventArgs e)
    {
        if (_receiverSession is not null)
        {
            await _receiverSession.DisconnectAsync();
            await _receiverSession.DisposeAsync();
            _receiverSession = null;
        }

        _receiverWindow?.Close();
        _receiverWindow = null;
        ConnectButton.IsEnabled = true;
        DisconnectButton.IsEnabled = false;
        ReceiverStatusText.Text = "Disconnected";
    }

    private StreamProfile BuildProfile()
    {
        var monitor = (MonitorInfo?)MonitorComboBox.SelectedItem ?? throw new InvalidOperationException("Please select a monitor.");
        return new StreamProfile(
            monitor.Id,
            (ResolutionPreset)(ResolutionComboBox.SelectedItem ?? ResolutionPreset.Auto),
            (int)(FpsComboBox.SelectedItem ?? 60),
            (int)BitrateSlider.Value,
            (VideoCodec)(CodecComboBox.SelectedItem ?? VideoCodec.H264),
            CaptureAllDisplaysCheckBox.IsChecked == true,
            ScalingMode.FitToScreen);
    }

    private async Task PersistSettingsAsync()
    {
        var monitor = (MonitorInfo?)MonitorComboBox.SelectedItem;
        _settings = new AppSettings
        {
            ControlPort = int.TryParse(PortTextBox.Text, out var port) ? port : 5000,
            LastSenderIp = SenderIpTextBox.Text.Trim(),
            LastMonitorId = monitor?.Id ?? string.Empty,
            Resolution = (ResolutionPreset)(ResolutionComboBox.SelectedItem ?? ResolutionPreset.Auto),
            FramesPerSecond = (int)(FpsComboBox.SelectedItem ?? 60),
            BitrateMbps = (int)BitrateSlider.Value,
            Codec = (VideoCodec)(CodecComboBox.SelectedItem ?? VideoCodec.H264),
            WindowWidth = Width,
            WindowHeight = Height,
            ShowStatsOverlay = ShowOverlayCheckBox.IsChecked == true,
            ScalingMode = ScalingMode.FitToScreen,
        };

        await _settingsRepository.SaveAsync(_settings);
    }

    private static string FormatStats(StreamStatistics stats)
        => $"Status: {stats.Status}\nState: {stats.ConnectionState}\nFPS: {stats.FramesPerSecond:0}\nBitrate: {stats.BitrateMbps:0.0} Mbps\nLatency: {stats.LatencyMilliseconds:0} ms\nPacket Loss: {stats.PacketLossPercent:0.0}%\nResolution: {stats.Width}x{stats.Height}\nCodec: {stats.Codec}\nCPU: {stats.CpuPercent:0.0}%\nGPU: {stats.GpuPercent:0.0}%";

    private async void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        try
        {
            await PersistSettingsAsync();
            if (_senderSession is not null)
            {
                await _senderSession.DisposeAsync();
            }

            if (_receiverSession is not null)
            {
                await _receiverSession.DisposeAsync();
            }
        }
        catch
        {
        }
    }
}
