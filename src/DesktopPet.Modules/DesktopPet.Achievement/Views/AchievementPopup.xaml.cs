using System.Windows;
using System.Windows.Media.Animation;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Modules.DesktopPet.Achievement.Views;

public partial class AchievementPopup : Window
{
    private readonly Storyboard _fadeIn;
    private readonly Storyboard _fadeOut;

    public AchievementPopup()
    {
        InitializeComponent();

        _fadeIn = new Storyboard();
        var fadeInAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));
        Storyboard.SetTargetProperty(fadeInAnim, new PropertyPath(OpacityProperty));
        _fadeIn.Children.Add(fadeInAnim);

        _fadeOut = new Storyboard();
        var fadeOutAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500));
        Storyboard.SetTargetProperty(fadeOutAnim, new PropertyPath(OpacityProperty));
        _fadeOut.Children.Add(fadeOutAnim);
    }

    public void ShowPopup(AchievementEntity achievement)
    {
        NameText.Text = achievement.Name;
        Left = 20;
        Top = 20;

        _fadeIn.Begin(this);
        Show();
        Activate();

        var timer = new System.Windows.Threading.DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(3);
        timer.Tick += (s, e) =>
        {
            timer.Stop();
            _fadeOut.Begin(this);
            _fadeOut.Completed += (s2, e2) => Close();
        };
        timer.Start();
    }
}
