using System.Windows;
using DesktopPet.Modules.DesktopPet.Achievement.Services;
using DesktopPet.Modules.DesktopPet.Achievement.ViewModels;

namespace DesktopPet.Modules.DesktopPet.Achievement.Views;

public partial class AchievementWindow : Window
{
    private readonly AchievementService _service;
    private readonly AchievementListViewModel _viewModel;

    public AchievementWindow(AchievementService service)
    {
        InitializeComponent();
        _service = service;
        _viewModel = new AchievementListViewModel();
        DataContext = _viewModel;
    }

    protected override async void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var items = await _service.GetAchievementViewModelsAsync();
        _viewModel.UpdateFrom(items);
    }
}
