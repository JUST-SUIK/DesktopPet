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

        ordis.Dialogues = new Dictionary<string, List<string>>
        {
            ["click"] = new()
            {
                "Operator，有什么需要吗？",
                "Ordis 在此，请下令。",
                "怎么了，Operator？",
                "Ordis 待命中——有事吗？"
            },
            ["double_click"] = new()
            {
                "Operator，请确认你需要什么。Ordis 不是玩具——**好吧，也许有一点。**",
                "双击——**像是扣扳机。**——Ordis 在等候指令。"
            },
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
            },
            ["wave"] = new()
            {
                "Ordis 在此。",
                "Operator 需要什么？"
            },
            ["jump"] = new()
            {
                "**啊！**——Ordis 被吓了一跳。但没关系。",
                "请不要突然移动 Ordis——**否则我会——**不，没什么。Ordis 很好。"
            },
            ["dragged"] = new()
            {
                "正在重新定位——**被拖着走。像垃圾。**——Ordis 不介意。",
                "Operator 在移动 Ordis。目的地未知——**就像我的过去。**——Ordis 准备好了。"
            },
            ["sleep"] = new()
            {
                "Ordis 进入低功耗模式——**暂时关闭。暂时的。**——晚安，Operator。",
                "休眠中——**那些记忆会在梦里回来。**——Zzz..."
            }
        };

        _characters[ordis.Id] = ordis;
    }
}
