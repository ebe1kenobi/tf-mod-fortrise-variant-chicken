using FortRise;
using Monocle;

namespace TFModFortRiseVariantChicken;

public class TextureRegistry : IRegisterable
{
  public static ISubtextureEntry Icon { get; private set; } = null!;
  public static ISubtextureEntry SheetEntry { get; private set; } = null!;
  public static ISubtextureEntry ScarfEntry { get; private set; } = null!;

  // Planche de 6 images de 12x12 : repos, marche x2, coup de bec, battement, chute.
  public static Subtexture Sheet => SheetEntry?.Subtexture;

  // Meme planche, seulement l'echarpe, en blanc : teintee a la couleur du joueur.
  public static Subtexture Scarf => ScarfEntry?.Subtexture;

  public static void Register(IModContent content, IModRegistry registry)
  {
    Icon = registry.Subtextures.RegisterTexture(content.Root.GetRelativePath("Content/Atlas/chicken_icon.png"));
    SheetEntry = registry.Subtextures.RegisterTexture(content.Root.GetRelativePath("Content/Atlas/chicken.png"));
    ScarfEntry = registry.Subtextures.RegisterTexture(content.Root.GetRelativePath("Content/Atlas/chicken_scarf.png"));
  }
}
