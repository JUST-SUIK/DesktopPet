namespace DesktopPet.Modules.DesktopPet.Pet.Models;

/// <summary>
/// 桌宠动画定义
/// </summary>
public class PetAnimation
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<PetFrame> Frames { get; set; } = new();
    public TimeSpan FrameDuration { get; set; } = TimeSpan.FromMilliseconds(200);
    public bool IsLooping { get; set; } = true;
}

/// <summary>
/// 动画帧
/// </summary>
public class PetFrame
{
    public string SpritePath { get; set; } = string.Empty;
    public Point Offset { get; set; } = new(0, 0);
    public double Rotation { get; set; }
    public double Scale { get; set; } = 1.0;
}

/// <summary>
/// 点结构
/// </summary>
public record struct Point(double X, double Y);
