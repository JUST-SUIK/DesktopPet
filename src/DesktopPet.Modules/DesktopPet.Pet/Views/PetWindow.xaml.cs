using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DesktopPet.Modules.DesktopPet.Pet.Services;
using DesktopPet.Modules.DesktopPet.Pet.ViewModels;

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
        Dispatcher.Invoke(() =>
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
        Dispatcher.Invoke(() =>
        {
            ChatText.Text = text;
            ChatBubble.Visibility = Visibility.Visible;

            _hideBubbleTimer.Interval = TimeSpan.FromSeconds(seconds);
            _hideBubbleTimer.Start();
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

    private async void VoiceButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.ToggleVoiceInput != null)
        {
            await _viewModel.ToggleVoiceInput();
        }
    }

    public void ShowVoiceButton(bool visible)
    {
        Dispatcher.Invoke(() =>
        {
            VoiceButton.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        });
    }

    private void UpdateVoiceButtonState()
    {
        _isVoiceActive = _viewModel.IsVoiceActive;
        VoiceIcon.Text = _isVoiceActive ? "🔴" : "🎤";
        VoiceButton.Background = _isVoiceActive
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 0, 0))
            : System.Windows.Media.Brushes.Transparent;
    }
}
