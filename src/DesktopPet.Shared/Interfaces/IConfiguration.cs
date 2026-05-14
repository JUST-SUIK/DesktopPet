namespace DesktopPet.Shared.Interfaces;

/// <summary>
/// 配置管理接口
/// </summary>
public interface IConfiguration
{
    T Get<T>(string key);
    T Get<T>(string key, T defaultValue);
    void Set<T>(string key, T value);
    void Save();
    void Load();
}
