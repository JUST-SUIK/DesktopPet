using Microsoft.Extensions.Logging;

namespace DesktopPet.Core.Logging;

/// <summary>
/// 日志服务
/// </summary>
public static class Logger
{
    private static ILogger? _logger;

    public static void Initialize(ILogger logger)
    {
        _logger = logger;
    }

    public static void Info(string message)
    {
        _logger?.LogInformation(message);
    }

    public static void Warning(string message)
    {
        _logger?.LogWarning(message);
    }

    public static void Error(string message, Exception? ex = null)
    {
        if (ex != null)
            _logger?.LogError(ex, message);
        else
            _logger?.LogError(message);
    }

    public static void Debug(string message)
    {
        _logger?.LogDebug(message);
    }
}
