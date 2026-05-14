using System.IO;
using System.Text.Json;
using DesktopPet.Shared.Interfaces;

namespace DesktopPet.Core.Configuration;

/// <summary>
/// JSON配置管理实现
/// </summary>
public class JsonConfiguration : IConfiguration
{
    private readonly string _configPath;
    private Dictionary<string, JsonElement> _config = new();
    private readonly object _lock = new();

    public JsonConfiguration(string configPath = "appsettings.json")
    {
        // 如果 configPath 是相对路径，则基于 exe 所在目录解析
        _configPath = Path.IsPathRooted(configPath)
            ? configPath
            : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configPath);
        Load();
    }

    public T Get<T>(string key)
    {
        lock (_lock)
        {
            var value = GetValue(key);
            if (value is not null)
                return value.Value.Deserialize<T>() ?? default!;
            return default!;
        }
    }

    public T Get<T>(string key, T defaultValue)
    {
        lock (_lock)
        {
            var value = GetValue(key);
            if (value is not null)
                return value.Value.Deserialize<T>() ?? defaultValue;
            return defaultValue;
        }
    }

    private JsonElement? GetValue(string key)
    {
        var parts = key.Split('.');
        if (parts.Length == 1)
        {
            return _config.TryGetValue(key, out var v) ? v : null;
        }

        // 支持嵌套路径，如 "AI.ApiKey" → _config["AI"]["ApiKey"]
        if (!_config.TryGetValue(parts[0], out var current))
            return null;

        for (int i = 1; i < parts.Length; i++)
        {
            if (current.ValueKind != JsonValueKind.Object)
                return null;
            if (!current.TryGetProperty(parts[i], out current))
                return null;
        }

        return current;
    }

    public void Set<T>(string key, T value)
    {
        lock (_lock)
        {
            var json = JsonSerializer.Serialize(value);
            _config[key] = JsonSerializer.Deserialize<JsonElement>(json);
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            var json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configPath, json);
        }
    }

    public void Load()
    {
        lock (_lock)
        {
            if (File.Exists(_configPath))
            {
                var json = File.ReadAllText(_configPath);
                _config = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json) ?? new();
            }
        }
    }
}
