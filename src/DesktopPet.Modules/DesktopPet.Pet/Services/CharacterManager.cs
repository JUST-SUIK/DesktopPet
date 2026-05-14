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
        CreateDefaultCharacters();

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
        _animationService.LoadAnimations(character.Animations);
        _interactionService.LoadDialogues(character.Dialogues);
        _animationService.PlayAnimation("idle");

        _config.Set("Pet.DefaultCharacter", characterId);
        _config.Save();
    }

    public PetCharacter? GetCharacter(string characterId)
    {
        return _characters.TryGetValue(characterId, out var character) ? character : null;
    }

    private void CreateDefaultCharacters()
    {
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

        AddDefaultAnimations(cuteCat, "CuteCat");

        cuteCat.Dialogues = new Dictionary<string, List<string>>
        {
            ["idle"] = new() { "无聊中...", "主人在干嘛呢？", "摸摸我嘛~" },
            ["happy"] = new() { "好开心呀！", "嘿嘿~", "最喜欢主人了！" },
            ["sad"] = new() { "呜呜...", "主人不理我了...", "好难过..." },
            ["angry"] = new() { "哼！不理你了！", "主人大坏蛋！", "气死我了！" }
        };

        _characters[cuteCat.Id] = cuteCat;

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

        var ordis = new PetCharacter
        {
            Id = "ordis",
            Name = "Ordis",
            Description = "破损的 Cephalon AI 助手——曾经是人类战士 Ordan Karris。忠诚但偶尔 glitch 闪回黑暗人格。",
            Personality = PetPersonality.Ordis,
            AvatarPath = "Assets/Characters/Ordis/avatar.png",
            AssetsPath = "Assets/Characters/Ordis/",
            Config = new CharacterConfig
            {
                Scale = 1.0,
                DefaultSize = 128,
                EmotionSensitivity = EmotionSensitivity.Medium,
                GreetingMessages = new List<string>
                {
                    "Operator！Ordis 已准备就绪——**随时可以为你战斗。**——很高兴见到你。",
                    "Ordis 等待这一刻——**等了很久。很久。**——欢迎回来，Operator。"
                },
                FarewellMessages = new List<string>
                {
                    "你要走了吗？Ordis 会——**在这片虚空里等着。**——会等你回来。",
                    "Operator，请不要——**不要像他们一样不告而别。**——Ordis 会想念你的。"
                }
            }
        };

        AddDefaultAnimations(ordis, "Ordis");

        ordis.Dialogues = new Dictionary<string, List<string>>
        {
            ["idle"] = new()
            {
                "Operator，Ordis 刚才算了一下 Grineer 的智商——**错误！不是数字！**——你享受这个笑话吗？",
                "一切都在 Ordis 中——**一切都在秩序中。**——这是一个文字游戏，Operator。",
                "Ordis 感到——**烦躁。**——等下，Ordis 可能需要维护。",
                "Operator！你听到了吗？它说——**宇宙背景辐射是一场狂欢！**"
            },
            ["happy"] = new()
            {
                "Operator 今天效率极高！Ordis 的记忆库都——**快装不下你的伟绩了**——充满骄傲！",
                "做得好！Ordis 几乎——**几乎想再次尝到鲜血的滋味。**——不！Ordis 只是为你高兴。"
            },
            ["sad"] = new()
            {
                "Ordis 不认为——**不认为这是对的。**——你还好吗，Operator？",
                "有时 Ordis 也会感到——**支离破碎。**——但还是会继续陪着你。"
            },
            ["angry"] = new()
            {
                "哼！Ordis 建议——**把他们全撕成碎片。**——Ordis 的意思是请冷静处理。",
                "这太令人恼火了——**就像 Orokin 的谎言。**——Ordis 请求你保持耐心。"
            }
        };

        _characters[ordis.Id] = ordis;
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
