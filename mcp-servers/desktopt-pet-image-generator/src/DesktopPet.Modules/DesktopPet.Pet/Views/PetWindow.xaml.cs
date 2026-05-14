using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using DesktopPet.Modules.DesktopPet.Pet.ViewModels;

namespace DesktopPet.Modules.DesktopPet.Pet.Views;

/// <summary>
/// PetWindow 的交互逻辑
/// </summary>
public partial class PetWindow : Window
{
    private readonly PetViewModel _viewModel;
    private bool _isDragging;
    private Point _dragStartPoint;

    public PetWindow(PetViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        // 订阅属性变化
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // 初始化位置
        Loaded += OnWindowLoaded;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        // 默认位置：右下角
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Width - Width - 20;
        Top = workArea.Height - Height - 20;

        // 更新角色菜单
        UpdateCharacterMenu();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            switch (e.PropertyName)
            {
                case nameof(PetViewModel.CurrentSpritePath):
                    UpdateSprite();
                    break;
                case nameof(PetViewModel.IsDialogueVisible):
                    ChatBubble.Visibility = _viewModel.IsDialogueVisible
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                    break;
                case nameof(PetViewModel.CurrentCharacter):
                    UpdateCharacterMenu();
                    break;
            }
        });
    }

    private void UpdateSprite()
    {
        var spritePath = _viewModel.CurrentSpritePath;

        if (string.IsNullOrEmpty(spritePath) || !File.Exists(spritePath))
        {
            // 显示占位符
            Placeholder.Visibility = Visibility.Visible;
            LeftEye.Visibility = Visibility.Visible;
            RightEye.Visibility = Visibility.Visible;
            LeftPupil.Visibility = Visibility.Visible;
            RightPupil.Visibility = Visibility.Visible;
            PetSprite.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(spritePath, UriKind.RelativeOrAbsolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();

            PetSprite.Source = bitmap;
            PetSprite.Visibility = Visibility.Visible;

            // 隐藏占位符
            Placeholder.Visibility = Visibility.Collapsed;
            LeftEye.Visibility = Visibility.Collapsed;
            RightEye.Visibility = Visibility.Collapsed;
            LeftPupil.Visibility = Visibility.Collapsed;
            RightPupil.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load sprite: {ex.Message}");
        }
    }

    private void UpdateCharacterMenu()
    {
        CharacterSubMenu.Items.Clear();

        foreach (var character in _viewModel.AvailableCharacters)
        {
            var menuItem = new MenuItem
            {
                Header = character.Name,
                Tag = character.Id
            };

            if (_viewModel.CurrentCharacter?.Id == character.Id)
            {
                menuItem.IsChecked = true;
            }

            menuItem.Click += (s, e) =>
            {
                _viewModel.SwitchCharacter(character.Id);
                UpdateCharacterMenu();
            };

            CharacterSubMenu.Items.Add(menuItem);
        }
    }

    #region 鼠标事件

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
                // 点击
                _viewModel.OnClick(endPoint.X, endPoint.Y);
            }
            else
            {
                // 拖拽结束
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

            // 边界检测
            var workArea = SystemParameters.WorkArea;
            Left = Math.Max(workArea.Left, Math.Min(Left, workArea.Right - Width));
            Top = Math.Max(workArea.Top, Math.Min(Top, workArea.Bottom - Height));

            _viewModel.OnDragMove(delta.X, delta.Y);
        }
    }

    private void PetCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        PetContextMenu.IsOpen = true;
    }

    #endregion

    #region 菜单事件

    private void TopMost_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem)
        {
            Topmost = menuItem.IsChecked;
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        // TODO: 打开设置窗口
        MessageBox.Show("设置功能开发中...", "DesktopPet", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    #endregion
}
