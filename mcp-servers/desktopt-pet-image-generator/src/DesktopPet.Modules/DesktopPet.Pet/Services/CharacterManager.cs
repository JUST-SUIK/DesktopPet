using System.Text.Json;
using DesktopPet.Modules.DesktopPet.Pet.Models;
using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

/// <summary>
/// 角色管理器实现
/// </summary>
public class CharacterManager : ICharacterManager
{
    private readonly IConfiguration _config;
    private readonly IAnimationService _animationService;
    private readonly IInteractionService _interactionService;
    private readonly Dictionary<string, PetCharacter> _characters = new();
    private PetCharacter? _currentCharacter;

    public PetCharacter? CurrentCharacter => _currentCharacter;
    public IReadOnlyList<PetCharacter> AvailableCharacters => _characters.Values.ToList();

    public CharacterManager(
        IConfiguration config,
        IAnimationService animationService,
        IInteractionService interactionService)
    {
        _config = config;
        _animationService = animationService;
        _interactionService = interactionService;
    }

    public void LoadCharacters(string configPath)
    {
        if (!File.Exists(configPath))
        {
            // 创建默认角色配置
            CreateDefaultCharacters();
            return;
        }

        try
        {
            var json = File.ReadAllText(configPath);
            var characters = JsonSerializer.Deserialize<List<PetCharacter>>(json);

            if (characters != null)
            {
                foreach (var character in characters)
                {
                    _characters[character.Id] = character;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load characters: {ex.Message}");
            CreateDefaultCharacters();
        }

        // 加载上次选择的角色
        var lastCharacterId = _config.Get<string>("Pet.DefaultCharacter", "cute_cat");
        if (_characters.ContainsKey(lastCharacterId))
        {
            SwitchCharacter(lastCharacterId);
        }
        else if (_characters.Count > 0)
        {
            SwitchCharacter(_characters.Keys.First());
        }
    }

    public void SwitchCharacter(string characterId)
    {
        if (!_characters.TryGetValue(characterId, out var character))
        {
            System.Diagnostics.Debug.WriteLine($"Character not found: {characterId}");
            return;
        }

        _currentCharacter = character;

        // 加载动画
        _animationService.LoadAnimations(character.Animations);

        // 加载对话
        _interactionService.LoadDialogues(character.Dialogues);

        // 切换到待机动画
        _animationService.PlayAnimation("idle");

        // 保存选择
        _config.Set("Pet.DefaultCharacter", characterId);
        _config.Save();
    }

    public PetCharacter? GetCharacter(string characterId)
    {
        return _characters.TryGetValue(characterId, out var character) ? character : null;
    }

    private void CreateDefaultCharacters()
    {
        // 创建小可爱猫
        var cuteCat = new PetCharacter
        {
            Id = "cute_cat",
            Name = "小可爱",
            Description = "一只可爱的小猫咪，喜欢撒娇卖萌",
            Personality = PetPersonality.Cute,
            AvatarPath = "Assets/Characters/CuteCat/avatar.png",
            AssetsPath = "Assets/Characters/CuteCat/",
            Config = new CharacterConfig
            {
                Scale = 1.0,
                DefaultSize = 128,
                EmotionSensitivity = EmotionSensitivity.Medium,
                GreetingMessages = new List<string> { "喵~主人好！", "你来啦，好开心！" },
                FarewellMessages = new List<string> { "主人要走了吗？呜呜...", "下次要来看我哦~" }
            }
        };

        // 添加动画
        AddDefaultAnimations(cuteCat, "CuteCat");

        // 添加对话
        cuteCat.Dialogues = new Dictionary<string, List<string>>
        {
            ["idle"] = new() { "无聊中...", "主人在干嘛呢？", "摸摸我嘛~" },
            ["happy"] = new() { "好开心呀！", "嘿嘿~", "最喜欢主人了！" },
            ["sad"] = new() { "呜呜...", "主人不理我了...", "好难过..." },
            ["angry"] = new() { "哼！不理你了！", "主人大坏蛋！", "气死我了！" }
        };

        _characters[cuteCat.Id] = cuteCat;

        // 创建傲娇兔
        var tsundereBunny = new PetCharacter
        {
            Id = "tsundere_bunny",
            Name = "傲娇兔",
            Description = "一只傲娇的小兔子，嘴上嫌弃但其实很关心你",
            Personality = PetPersonality.Tsundere,
            AvatarPath = "Assets/Characters/TsundereBunny/avatar.png",
            AssetsPath = "Assets/Characters/TsundereBunny/",
            Config = new CharacterConfig
            {
                Scale = 1.0,
                DefaultSize = 128,
                EmotionSensitivity = EmotionSensitivity.Low,
                GreetingMessages = new List<string> { "哼，你来了？我才没有等你呢！", "...随便你来不来。" },
                FarewellMessages = new List<string> { "走就走呗，谁稀罕！", "...记得回来。" }
            }
        };

        AddDefaultAnimations(tsundereBunny, "TsundereBunny");

        tsundereBunny.Dialogues = new Dictionary<string, List<string>>
        {
            ["idle"] = new() { "才不是在等你呢！", "...哼。", "别误会，我只是无聊。" },
            ["happy"] = new() { "才、才没有很开心！", "...算了，今天心情不错。" },
            ["sad"] = new() { "才没有难过！", "...你管我。" },
            ["angry"] = new() { "哼！再也不理你了！", "大笨蛋！" }
        };

        _characters[tsundereBunny.Id] = tsundereBunny;
    }

    private void AddDefaultAnimations(PetCharacter character, string assetsDir)
    {
        var basePath = $"Assets/Characters/{assetsDir}";

        character.Animations = new Dictionary<string, PetAnimation>
        {
            ["idle"] = new()
            {
                Id = "idle",
                Name = "待机",
                FrameDuration = TimeSpan.FromMilliseconds(500),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/idle.png" }
                }
            },
            ["happy"] = new()
            {
                Id = "happy",
                Name = "开心",
                FrameDuration = TimeSpan.FromMilliseconds(200),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/happy.png" }
                }
            },
            ["sad"] = new()
            {
                Id = "sad",
                Name = "难过",
                FrameDuration = TimeSpan.FromMilliseconds(500),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/sad.png" }
                }
            },
            ["angry"] = new()
            {
                Id = "angry",
                Name = "生气",
                FrameDuration = TimeSpan.FromMilliseconds(300),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/angry.png" }
                }
            },
            ["wave"] = new()
            {
                Id = "wave",
                Name = "挥手",
                FrameDuration = TimeSpan.FromMilliseconds(200),
                IsLooping = false,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/wave_01.png" },
                    new() { SpritePath = $"{basePath}/wave_02.png" },
                    new() { SpritePath = $"{basePath}/wave_03.png" },
                    new() { SpritePath = $"{basePath}/wave_04.png" }
                }
            },
            ["jump"] = new()
            {
                Id = "jump",
                Name = "跳跃",
                FrameDuration = TimeSpan.FromMilliseconds(150),
                IsLooping = false,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/jump_01.png" },
                    new() { SpritePath = $"{basePath}/jump_02.png" },
                    new() { SpritePath = $"{basePath}/jump_03.png" },
                    new() { SpritePath = $"{basePath}/jump_04.png" }
                }
            },
            ["dragged"] = new()
            {
                Id = "dragged",
                Name = "被拖拽",
                FrameDuration = TimeSpan.FromMilliseconds(200),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/dragged_01.png" },
                    new() { SpritePath = $"{basePath}/dragged_02.png" }
                }
            },
            ["sleep"] = new()
            {
                Id = "sleep",
                Name = "睡觉",
                FrameDuration = TimeSpan.FromMilliseconds(1000),
                IsLooping = true,
                Frames = new List<PetFrame>
                {
                    new() { SpritePath = $"{basePath}/sleep_01.png" },
                    new() { SpritePath = $"{basePath}/sleep_02.png" }
                }
            }
        };
    }
}
