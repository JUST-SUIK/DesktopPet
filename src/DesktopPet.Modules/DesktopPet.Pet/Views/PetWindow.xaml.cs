using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Modules.DesktopPet.Pet.ViewModels;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Pet.Views;

public partial class PetWindow : Window
{
    private readonly PetViewModel _viewModel;
    private readonly ICharacterRenderer _renderer;
    private readonly ContextMenu _contextMenu;
    private bool _isDragging;
    private Point _dragStartPoint;
    private readonly DispatcherTimer _hideBubbleTimer;
    private bool _isVoiceActive;

    /// <summary>
    /// Prompt 模板服务引用，由 PetModule 在初始化后注入。
    /// </summary>
    public IPromptTemplateService? PromptTemplateService { get; set; }

    public PetWindow(PetViewModel viewModel, ICharacterRenderer renderer)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _renderer = renderer;
        DataContext = _viewModel;

        _contextMenu = (ContextMenu)FindResource("PetContextMenu");
        PetCanvas.ContextMenu = _contextMenu;

        _hideBubbleTimer = new DispatcherTimer();
        _hideBubbleTimer.Tick += (s, e) =>
        {
            _hideBubbleTimer.Stop();
            ChatBubble.Visibility = Visibility.Collapsed;
        };

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += OnWindowLoaded;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;
        Left = screenWidth - Width - 50;
        Top = (screenHeight - Height) / 2;

        // Attach renderer to canvas
        _renderer.Attach(PetCanvas);
        _viewModel.InitializeRender("cute_cat");

        UpdateCharacterMenu();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            switch (e.PropertyName)
            {
                case nameof(PetViewModel.DialogueText):
                    ChatText.Text = _viewModel.DialogueText;
                    break;
                case nameof(PetViewModel.IsDialogueVisible):
                    ChatBubble.Visibility = _viewModel.IsDialogueVisible
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                    if (_viewModel.IsDialogueVisible)
                    {
                        _hideBubbleTimer.Stop();
                        _hideBubbleTimer.Interval = TimeSpan.FromSeconds(
                            _viewModel.DialogueDurationSeconds > 0
                                ? _viewModel.DialogueDurationSeconds
                                : 3);
                        _hideBubbleTimer.Start();
                    }
                    break;
                case nameof(PetViewModel.CurrentCharacter):
                    UpdateCharacterMenu();
                    // Re-render when character changes
                    if (_viewModel.CurrentCharacter != null)
                    {
                        _renderer.Render(
                            _viewModel.CurrentCharacter.Id,
                            "idle", 0);
                    }
                    break;
                case nameof(PetViewModel.CurrentEmotionText):
                    var emotionItem = (MenuItem)_contextMenu.Items[2];
                    emotionItem.Header = $"当前：{_viewModel.CurrentEmotionText}";
                    break;
                case nameof(PetViewModel.IsVoiceActive):
                    UpdateVoiceButtonState();
                    break;
                case nameof(PetViewModel.VoiceStatusText):
                    if (_viewModel.IsVoiceActive && !string.IsNullOrEmpty(_viewModel.VoiceStatusText))
                    {
                        ChatText.Text = _viewModel.VoiceStatusText;
                        ChatBubble.Visibility = Visibility.Visible;
                    }
                    break;
            }
        });
    }

    public void ShowBubble(string text, int seconds = 3)
    {
        Dispatcher.BeginInvoke(() =>
        {
            ChatText.Text = text;
            ChatBubble.Visibility = Visibility.Visible;

            _hideBubbleTimer.Interval = TimeSpan.FromSeconds(seconds);
            _hideBubbleTimer.Start();
        });
    }

    /// <summary>
    /// 停止气泡隐藏计时器（TTS 开始时调用，防止语音播放中气泡消失）
    /// </summary>
    public void CancelBubbleHideTimer()
    {
        Dispatcher.BeginInvoke(() => _hideBubbleTimer.Stop());
    }

    /// <summary>
    /// TTS 播完后隐藏气泡（由 App.xaml.cs 的 TtsCompleted 事件调用）
    /// </summary>
    public void HideBubble()
    {
        Dispatcher.BeginInvoke(() =>
        {
            _hideBubbleTimer.Stop();
            ChatBubble.Visibility = Visibility.Collapsed;
        });
    }

    private void UpdateCharacterMenu()
    {
        var characterSubMenu = (MenuItem)_contextMenu.Items[0];
        characterSubMenu.Items.Clear();

        foreach (var character in _viewModel.AvailableCharacters)
        {
            var menuItem = new MenuItem
            {
                Header = character.Name,
                Tag = character.Id,
                IsCheckable = true,
                IsChecked = _viewModel.CurrentCharacter?.Id == character.Id
            };

            menuItem.Click += (s, e) =>
            {
                _viewModel.SwitchCharacter(character.Id);
                PromptTemplateService?.SetActiveCharacter(character.Id);
                UpdateCharacterMenu();
            };

            characterSubMenu.Items.Add(menuItem);
        }
    }

    private void PetCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _dragStartPoint = e.GetPosition(this);
        PetCanvas.CaptureMouse();
        _viewModel.OnDragStart(_dragStartPoint.X, _dragStartPoint.Y);
    }

    private void PetCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            PetCanvas.ReleaseMouseCapture();

            var endPoint = e.GetPosition(this);
            var distance = (endPoint - _dragStartPoint).Length;

            if (distance < 5)
            {
                _viewModel.OnClick(endPoint.X, endPoint.Y);
            }
            else
            {
                _viewModel.OnDragEnd();
            }
        }
    }

    private void PetCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            var currentPoint = e.GetPosition(this);
            var delta = currentPoint - _dragStartPoint;

            Left += delta.X;
            Top += delta.Y;

            var workArea = SystemParameters.WorkArea;
            Left = Math.Max(workArea.Left, Math.Min(Left, workArea.Right - Width));
            Top = Math.Max(workArea.Top, Math.Min(Top, workArea.Bottom - Height));

            _viewModel.OnDragMove(delta.X, delta.Y);
        }
    }

    private void PetCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        _contextMenu.IsOpen = true;
    }

    private void TopMost_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem)
        {
            Topmost = menuItem.IsChecked;
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void OpenChat_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.RequestOpenChat?.Invoke();
    }

    private void OpenReport_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.RequestOpenReport?.Invoke();
    }

    private void OpenAchievement_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.RequestOpenAchievement?.Invoke();
    }

    private void OpenPromptDebug_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.RequestOpenPromptDebug?.Invoke();
    }

    private async void VoiceButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.ToggleVoiceInput != null)
        {
            await _viewModel.ToggleVoiceInput();
        }
    }

    public void ShowVoiceButton(bool visible)
    {
        Dispatcher.BeginInvoke(() =>
        {
            VoiceButton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        });
    }

    private void UpdateVoiceButtonState()
    {
        _isVoiceActive = _viewModel.IsVoiceActive;
        VoiceIcon.Text = _isVoiceActive ? "🔴" : "🎤";
        VoiceButton.Background = _isVoiceActive
            ? new SolidColorBrush(Color.FromArgb(40, 255, 0, 0))
            : Brushes.Transparent;

        if (_isVoiceActive)
            StartWaveAnimation();
        else
            StopWaveAnimation();
    }

    private Storyboard? _waveStoryboard;

    private void StartWaveAnimation()
    {
        if (_waveStoryboard != null) return;

        var rings = new[] { WaveRing1, WaveRing2, WaveRing3, WaveRing4 };
        var delays = new[] { 0, 300, 600, 900 };
        var duration = TimeSpan.FromMilliseconds(1400);

        _waveStoryboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

        for (int i = 0; i < rings.Length; i++)
        {
            var ring = rings[i];

            // Expand: 28 → 68
            var wAnim = new DoubleAnimation(28, 68, duration)
                { BeginTime = TimeSpan.FromMilliseconds(delays[i]) };
            Storyboard.SetTarget(wAnim, ring);
            Storyboard.SetTargetProperty(wAnim, new PropertyPath("Width"));
            _waveStoryboard.Children.Add(wAnim);

            var hAnim = new DoubleAnimation(28, 68, duration)
                { BeginTime = TimeSpan.FromMilliseconds(delays[i]) };
            Storyboard.SetTarget(hAnim, ring);
            Storyboard.SetTargetProperty(hAnim, new PropertyPath("Height"));
            _waveStoryboard.Children.Add(hAnim);

            // Fade: 0.5 → 0
            var oAnim = new DoubleAnimation(0.5, 0, duration)
                { BeginTime = TimeSpan.FromMilliseconds(delays[i]) };
            Storyboard.SetTarget(oAnim, ring);
            Storyboard.SetTargetProperty(oAnim, new PropertyPath("Opacity"));
            _waveStoryboard.Children.Add(oAnim);
        }

        _waveStoryboard.Begin();
    }

    private void StopWaveAnimation()
    {
        if (_waveStoryboard != null)
        {
            _waveStoryboard.Stop();
            _waveStoryboard = null;
        }
        WaveRing1.Opacity = WaveRing2.Opacity = WaveRing3.Opacity = WaveRing4.Opacity = 0;
        WaveRing1.Width = WaveRing2.Width = WaveRing3.Width = WaveRing4.Width = 28;
        WaveRing1.Height = WaveRing2.Height = WaveRing3.Height = WaveRing4.Height = 28;
    }
}
