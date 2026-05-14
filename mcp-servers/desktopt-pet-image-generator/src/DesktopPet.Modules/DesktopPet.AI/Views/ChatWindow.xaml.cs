using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Modules.DesktopPet.AI.Services;

namespace DesktopPet.Modules.DesktopPet.AI.Views;

/// <summary>
/// ChatWindow 的交互逻辑
/// </summary>
public partial class ChatWindow : Window
{
    private readonly IChatService _chatService;
    private bool _isProcessing;

    public ChatWindow(IChatService chatService)
    {
        InitializeComponent();
        _chatService = chatService;
    }

    private async void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !e.KeyboardModifiers.HasFlag(ModifierKeys.Shift))
        {
            e.Handled = true;
            await SendMessage();
        }
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        await SendMessage();
    }

    private async Task SendMessage()
    {
        var message = InputBox.Text.Trim();
        if (string.IsNullOrEmpty(message) || _isProcessing)
            return;

        _isProcessing = true;
        InputBox.Text = string.Empty;

        // 显示用户消息
        AddMessage("你", message, Colors.LightBlue, HorizontalAlignment.Right);

        // 显示加载状态
        var loadingBlock = AddMessage("小可爱", "思考中...", Colors.LightGray, HorizontalAlignment.Left);

        try
        {
            // 发送消息
            var response = await _chatService.SendMessageAsync(message);

            // 移除加载状态
            ChatMessages.Children.Remove(loadingBlock);

            // 显示回复
            AddMessage("小可爱", response, Colors.LightGreen, HorizontalAlignment.Left);
        }
        catch (Exception ex)
        {
            ChatMessages.Children.Remove(loadingBlock);
            AddMessage("系统", $"错误: {ex.Message}", Colors.LightCoral, HorizontalAlignment.Left);
        }
        finally
        {
            _isProcessing = false;
            ScrollToBottom();
        }
    }

    private TextBlock AddMessage(string sender, string message, Color background, HorizontalAlignment alignment)
    {
        var border = new Border
        {
            Background = new SolidColorBrush(background),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10),
            Margin = new Thickness(5),
            MaxWidth = 300,
            HorizontalAlignment = alignment
        };

        var stackPanel = new StackPanel();

        var senderBlock = new TextBlock
        {
            Text = sender,
            FontWeight = FontWeights.Bold,
            FontSize = 11,
            Foreground = Brushes.Gray,
            Margin = new Thickness(0, 0, 0, 3)
        };

        var messageBlock = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13
        };

        stackPanel.Children.Add(senderBlock);
        stackPanel.Children.Add(messageBlock);
        border.Child = stackPanel;

        ChatMessages.Children.Add(border);
        ScrollToBottom();

        return messageBlock;
    }

    private void ScrollToBottom()
    {
        ChatScrollViewer.ScrollToEnd();
    }
}
