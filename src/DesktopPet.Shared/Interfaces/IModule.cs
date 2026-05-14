namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// 模块接口 - 所有功能模块的基础接口
/// </summary>
public interface IModule
{
    string Name { get; }
    string Description { get; }
    Version Version { get; }

    void Initialize();
    void Shutdown();
}
