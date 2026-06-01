using System.IO;
using System.Text.Json;
using DesktopPet.Modules.DesktopPet.Achievement.Models;
using DesktopPet.Modules.DesktopPet.Achievement.Services.ConditionHandlers;
using DesktopPet.Shared.Interfaces;
using DesktopPet.Shared.Models;
using Microsoft.Extensions.Logging;

namespace DesktopPet.Modules.DesktopPet.Achievement.Services;

public class AchievementService
{
    private readonly IEventBus _eventBus;
    private readonly AchievementManager _manager;
    private readonly IConfiguration _config;
    private readonly Dictionary<string, IConditionHandler> _handlers = new();
    private List<AchievementDefinition> _definitions = new();
    private DateTime _lastPopupTime = DateTime.MinValue;
    private readonly ILogger? _logger;

    private static readonly TimeSpan PopupCooldown = TimeSpan.FromSeconds(10);

    public event EventHandler<AchievementUnlockedEvent>? AchievementUnlocked;

    public AchievementService(
        IEventBus eventBus,
        AchievementManager manager,
        IConfiguration config,
        ILogger<AchievementService>? logger = null)
    {
        _eventBus = eventBus;
        _manager = manager;
        _config = config;
        _logger = logger;

        RegisterHandler(new EventCountHandler());
        RegisterHandler(new CumulativeHandler());
        RegisterHandler(new StreakHandler());
    }

    private void RegisterHandler(IConditionHandler handler)
    {
        _handlers[handler.ConditionType] = handler;
    }

    public void Start()
    {
        LoadConfig();
        SubscribeEvents();
        _ = ScanExistingDataAsync();
    }

    public void Stop() { }

    private void LoadConfig()
    {
        var configPath = _config.Get<string>("Achievement:ConfigPath", "achievements.json");
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var fullPath = Path.Combine(baseDir, configPath);

        if (!File.Exists(fullPath))
        {
            _logger?.LogWarning("Achievement config not found at {Path}, using empty list", fullPath);
            _definitions = new List<AchievementDefinition>();
            return;
        }

        try
        {
            var json = File.ReadAllText(fullPath);
            var config = JsonSerializer.Deserialize<AchievementConfig>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            _definitions = config?.Achievements ?? new List<AchievementDefinition>();
            _logger?.LogInformation("Loaded {Count} achievement definitions", _definitions.Count);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to load achievement config, using empty list");
            _definitions = new List<AchievementDefinition>();
        }
    }

    private void SubscribeEvents()
    {
        _eventBus.Subscribe<ChatSentEvent>(e => OnEvent(e, "chat_sent"));
        _eventBus.Subscribe<PetInteractionEvent>(e => OnEvent(e, $"pet_{e.Type}"));
        _eventBus.Subscribe<HealthActionEvent>(e => OnEvent(e, e.Action));
        _eventBus.Subscribe<CharacterSwitchEvent>(e => OnEvent(e, "character_switch"));
    }

    private async void OnEvent(IEvent evt, string eventName)
    {
        foreach (var def in _definitions.Where(d => d.Condition.Event == eventName))
        {
            try
            {
                var existing = await _manager.GetAsync(def.Id);
                if (existing?.UnlockedAt != null)
                    continue;

                if (def.Condition.Type == "event_count")
                {
                    var newProgress = (existing?.Progress ?? 0) + 1;
                    await _manager.UpdateProgressAsync(def.Id, newProgress);
                }

                if (!_handlers.TryGetValue(def.Condition.Type, out var handler))
                {
                    _logger?.LogWarning("Unknown condition type: {Type} for achievement {Id}", def.Condition.Type, def.Id);
                    continue;
                }

                var updatedExisting = await _manager.GetAsync(def.Id);
                var progress = updatedExisting?.Progress ?? 0;
                Console.WriteLine($"[DEBUG:Achievement] Checking: {def.Id} ({def.Name}) — progress={progress}/{def.Condition.Threshold}");
                var result = await handler.CheckAsync(def, updatedExisting, _manager);
                if (result.Unlocked)
                {
                    await _manager.UnlockAsync(def);
                    Console.WriteLine($"[DEBUG:Achievement] 🏆 UNLOCKED: {def.Id} ({def.Name})!");
                    var achievement = await _manager.GetAsync(def.Id);
                    if (achievement != null)
                    {
                        var unlockedEvent = new AchievementUnlockedEvent(achievement);
                        _eventBus.Publish(unlockedEvent);
                        AchievementUnlocked?.Invoke(this, unlockedEvent);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Error checking achievement {Id}", def.Id);
            }
        }
    }

    private async Task ScanExistingDataAsync()
    {
        foreach (var def in _definitions.Where(d => d.Condition.Type == "cumulative"))
        {
            var existing = await _manager.GetAsync(def.Id);
            if (existing?.UnlockedAt != null) continue;

            var result = await _handlers["cumulative"].CheckAsync(def, existing, _manager);
            if (result.Unlocked)
            {
                await _manager.UnlockAsync(def);
                var achievement = await _manager.GetAsync(def.Id);
                if (achievement != null)
                {
                    _eventBus.Publish(new AchievementUnlockedEvent(achievement));
                }
            }
        }
    }

    public bool CanShowPopup()
    {
        var now = DateTime.Now;
        if (now - _lastPopupTime < PopupCooldown)
            return false;
        _lastPopupTime = now;
        return true;
    }

    public async Task<List<AchievementViewModel>> GetAchievementViewModelsAsync()
    {
        var allDb = (await _manager.GetAllAsync()).ToList();
        return _definitions.Select(def =>
        {
            var db = allDb.FirstOrDefault(a => a.AchievementId == def.Id);
            return new AchievementViewModel
            {
                Id = def.Id,
                Name = def.Name,
                Description = def.Description,
                Icon = def.Icon,
                Hidden = def.Hidden,
                IsUnlocked = db?.UnlockedAt != null,
                UnlockedAt = db?.UnlockedAt,
                Progress = db?.Progress ?? 0,
                Threshold = def.Condition.Threshold
            };
        }).ToList();
    }
}

public class AchievementViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "🏆";
    public bool Hidden { get; set; }
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
    public double Progress { get; set; }
    public double Threshold { get; set; }
    public double ProgressPercent => Threshold > 0 ? Math.Min(Progress / Threshold * 100, 100) : 0;
    public string DisplayName => (Hidden && !IsUnlocked) ? "???" : Name;
    public string DisplayDescription => (Hidden && !IsUnlocked) ? "未发现的成就" : Description;
}
