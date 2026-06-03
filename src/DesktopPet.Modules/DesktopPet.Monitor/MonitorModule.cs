using DesktopPet.Modules.DesktopPet.Monitor.Monitors;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Monitor;

/// <summary>
/// 监控模块
/// </summary>
public class MonitorModule : IModule
{
    private readonly IEventBus _eventBus;
    private AppMonitor? _appMonitor;
    private InputMonitor? _inputMonitor;
    private AwayDetector? _awayDetector;
    private WebsiteMonitor? _websiteMonitor;

    public string Name => "Monitor";
    public string Description => "电脑使用监控模块";
    public Version Version => new(1, 0, 0);

    public MonitorModule(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public void Initialize()
    {
        _appMonitor = new AppMonitor(_eventBus);
        _inputMonitor = new InputMonitor(_eventBus);
        _awayDetector = new AwayDetector(_eventBus);
        _websiteMonitor = new WebsiteMonitor(_eventBus);

        _appMonitor.Start();
        _inputMonitor.Start();
        _awayDetector.Start();
        _websiteMonitor.Start();
    }

    public void Shutdown()
    {
        _appMonitor?.Dispose();
        _inputMonitor?.Dispose();
        _awayDetector?.Dispose();
        _websiteMonitor?.Dispose();
    }

    public InputMonitor? GetInputMonitor() => _inputMonitor;
    public AwayDetector? GetAwayDetector() => _awayDetector;
    public IInputMonitor? InputMonitor => _inputMonitor;
    public IAwayDetector? AwayDetector => _awayDetector;
}
