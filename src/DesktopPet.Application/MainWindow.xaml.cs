using System.Windows;
using System.Windows.Input;
using DesktopPet.Modules.DesktopPet.Monitor;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;

namespace DesktopPet.App;

/// <summary>
/// MainWindow 的交互逻辑
/// </summary>
public partial class MainWindow : Window
{
    private readonly IEventBus _eventBus;
    private readonly MonitorModule _monitorModule;
    private bool _isDragging;
    private Point _dragStartPoint;

    public MainWindow(IEventBus eventBus, MonitorModule monitorModule)
    {
        InitializeComponent();
        _eventBus = eventBus;
        _monitorModule = monitorModule;

        // 订阅事件
        _eventBus.Subscribe<AppChangedEvent>(OnAppChanged);
        _eventBus.Subscribe<UserLeftEvent>(OnUserLeft);
        _eventBus.Subscribe<UserReturnedEvent>(OnUserReturned);

        // 初始位置
        Loaded += (_, _) =>
        {
            Left = SystemParameters.WorkArea.Width - Width - 20;
            Top = SystemParameters.WorkArea.Height - Height - 20;
        };
    }

    private void OnAppChanged(AppChangedEvent e)
    {
        Dispatcher.Invoke(() =>
        {
            // 可以在这里更新桌宠状态
            System.Diagnostics.Debug.WriteLine($"App changed: {e.AppName}");
        });
    }

    private void OnUserLeft(UserLeftEvent e)
    {
        Dispatcher.Invoke(() =>
        {
            ShowBubble("你去哪了？我好无聊...");
        });
    }

    private void OnUserReturned(UserReturnedEvent e)
    {
        Dispatcher.Invoke(() =>
        {
            ShowBubble($"欢迎回来！你离开了 {e.Duration.TotalMinutes:F1} 分钟");
        });
    }

    private void ShowBubble(string message)
    {
        ChatText.Text = message;
        ChatBubble.Visibility = Visibility.Visible;

        // 自动隐藏
        var timer = new System.Windows.Threading.DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(5);
        timer.Tick += (_, _) =>
        {
            ChatBubble.Visibility = Visibility.Collapsed;
            timer.Stop();
        };
        timer.Start();
    }

    private void PetCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _dragStartPoint = e.GetPosition(this);
        PetCanvas.CaptureMouse();
    }

    private void PetCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        PetCanvas.ReleaseMouseCapture();
    }

    private void PetCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            var currentPoint = e.GetPosition(this);
            Left += currentPoint.X - _dragStartPoint.X;
            Top += currentPoint.Y - _dragStartPoint.Y;
        }
    }

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SendMessage();
        }
    }

    private void Send_Click(object sender, RoutedEventArgs e)
    {
        SendMessage();
    }

    private void SendMessage()
    {
        var message = InputBox.Text.Trim();
        if (!string.IsNullOrEmpty(message))
        {
            // 处理消息（后续集成AI模块）
            ShowBubble($"你说: {message}");
            InputBox.Text = string.Empty;
        }
    }
}
