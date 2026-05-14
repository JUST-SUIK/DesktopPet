using System.Windows.Controls;

namespace DesktopPet.Modules.DesktopPet.Pet.Services;

public interface ICharacterRenderer
{
    string Name { get; }
    void Attach(Canvas canvas);
    void Render(string characterId, string emotion, int frameIndex);
    void Clear();
}
