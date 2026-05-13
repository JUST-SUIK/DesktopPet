using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.Views;
using DesktopPet.Shared.Interfaces;
using AchievementEntity = DesktopPet.Shared.Models.Achievement;

namespace DesktopPet.Modules.DesktopPet.Achievement;

public class AchievementModule : IModule
{
    private readonly AchievementService _service;
    private readonly AchievementManager _manager;
    private AchievementPopup? _popup;
    private AchievementWindow? _window;

    public string Name => "Achievement";
    public string Description => "成就系统";
    public Version Version => new(1, 0, 0);

    public AchievementService Service => _service;
    public AchievementManager Manager => _manager;

    public AchievementModule(AchievementService service, AchievementManager manager)
    {
        _service = service;
        _manager = manager;
    }

    public void Initialize()
    {
        _service.Start();
    }

    public void Shutdown()
    {
        _service.Stop();
    }

    public void ShowPopup(AchievementEntity achievement)
    {
        if (!_service.CanShowPopup()) return;

        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            if (_popup != null)
            {
                _popup.Close();
                _popup = null;
            }

            _popup = new AchievementPopup();
            _popup.Closed += (s, e) => _popup = null;
            _popup.ShowPopup(achievement);
        });
    }

    public void ShowWindow()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            if (_window == null)
            {
                _window = new AchievementWindow(_service);
                _window.Closed += (s, e) => _window = null;
            }
            _window.Show();
            _window.Activate();
        });
    }
}
