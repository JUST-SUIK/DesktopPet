using System.Windows;
using System.Windows.Media.Animation;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Modules.DesktopPet.Achievement.Views;

public partial class AchievementPopup : Window
{
    public AchievementPopup()
    {
        InitializeComponent();
    }

    public void ShowPopup(AchievementEntity achievement)
    {
        NameText.Text = achievement.Name;
        Left = 20;
        Top = 20;

        // Fade in
        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));
        BeginAnimation(OpacityProperty, fadeIn);

        Show();

        // Auto close after 3s with fade out
        var timer = new System.Windows.Threading.DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(3);
        timer.Tick += (s, e) =>
        {
            timer.Stop();
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500));
            fadeOut.Completed += (s2, e2) => Close();
            BeginAnimation(OpacityProperty, fadeOut);
        };
        timer.Start();
    }
}
