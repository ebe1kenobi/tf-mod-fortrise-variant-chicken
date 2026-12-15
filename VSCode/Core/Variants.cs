using FortRise;

namespace TFModFortRiseVariantChicken
{
  public class Variants : IRegisterable
  {
    public static IVariantEntry Chicken = null!;

    /// <summary>
    /// Le libelle de la case, en un seul endroit. C'est le seul repere fiable pour
    /// reconnaitre NOTRE case dans l'ecran des variantes (voir MyVariantToggle).
    /// </summary>
    public const string TITLE = "Chickens";

    public static void Register(IModContent content, IModRegistry registry)
    {
      Chicken = registry.Variants.RegisterVariant(TITLE, new()
      {
        // Header commun a tous mes mods : une seule colonne EBE1 MODS.
        Header = "EBE1 MODS",
        Title = TITLE,
        Flags = CustomVariantFlags.None,
        Icon = TextureRegistry.Icon
      });
    }
  }
}
