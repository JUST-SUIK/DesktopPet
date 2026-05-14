using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DesktopPet.Modules.DesktopPet.AI.Services;
using DesktopPet.Shared.Models;

namespace DesktopPet.Modules.DesktopPet.AI.Views;

/// <summary>
/// DailyReportWindow 的交互逻辑
/// </summary>
public partial class DailyReportWindow : Window
{
    private readonly IDailyReportService _reportService;
    private DateTime _currentDate = DateTime.Today;

    public DailyReportWindow(IDailyReportService reportService)
    {
        InitializeComponent();
        _reportService = reportService;
        UpdateDateDisplay();
    }

    private void UpdateDateDisplay()
    {
        DateText.Text = _currentDate.ToString("yyyy-MM-dd");
    }

    private void PrevDay_Click(object sender, RoutedEventArgs e)
    {
        _currentDate = _currentDate.AddDays(-1);
        UpdateDateDisplay();
    }

    private void NextDay_Click(object sender, RoutedEventArgs e)
    {
        _currentDate = _currentDate.AddDays(1);
        UpdateDateDisplay();
    }

    private async void Generate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ReportContent.Children.Clear();
            ReportContent.Children.Add(new TextBlock
            {
                Text = "正在生成报告...",
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 50, 0, 0)
            });

            var report = await _reportService.GenerateReportAsync(_currentDate);
            DisplayReport(report);
        }
        catch (Exception ex)
        {
            ReportContent.Children.Clear();
            ReportContent.Children.Add(new TextBlock
            {
                Text = $"生成失败: {ex.Message}",
                Foreground = Brushes.Red,
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 50, 0, 0)
            });
        }
    }

    private void DisplayReport(DailyReport report)
    {
        ReportContent.Children.Clear();

        // 概览卡片
        var overviewCard = CreateCard("📊 今日概览");
        var overviewGrid = new Grid();
        overviewGrid.ColumnDefinitions.Add(new ColumnDefinition());
        overviewGrid.ColumnDefinitions.Add(new ColumnDefinition());
        overviewGrid.ColumnDefinitions.Add(new ColumnDefinition());

        AddStatItem(overviewGrid, 0, FormatTime(report.TotalScreenTimeSeconds), "屏幕时间");
        AddStatItem(overviewGrid, 1, FormatTime(report.WorkTimeSeconds), "工作时间", Colors.Green);
        AddStatItem(overviewGrid, 2, FormatTime(report.EntertainmentTimeSeconds), "娱乐时间", Colors.Orange);

        ((StackPanel)overviewCard.Child).Children.Add(overviewGrid);
        ReportContent.Children.Add(overviewCard);

        // AI 总结
        if (!string.IsNullOrEmpty(report.AISummary))
        {
            var summaryCard = CreateCard("🤖 AI 总结");
            summaryCard.Background = new SolidColorBrush(Color.FromRgb(232, 245, 233));
            ((StackPanel)summaryCard.Child).Children.Add(new TextBlock
            {
                Text = report.AISummary,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14
            });
            ReportContent.Children.Add(summaryCard);
        }
    }

    private Border CreateCard(string title)
    {
        var card = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(15),
            Margin = new Thickness(0, 0, 0, 10)
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 10)
        });

        card.Child = stack;
        return card;
    }

    private void AddStatItem(Grid grid, int column, string value, string label, Color? color = null)
    {
        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };

        stack.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Foreground = color.HasValue ? new SolidColorBrush(color.Value) : Brushes.Black,
            HorizontalAlignment = HorizontalAlignment.Center
        });

        stack.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Center
        });

        Grid.SetColumn(stack, column);
        grid.Children.Add(stack);
    }

    private string FormatTime(int seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        if (time.TotalHours >= 1)
            return $"{time.TotalHours:F1}h";
        return $"{time.TotalMinutes:F0}m";
    }
}
