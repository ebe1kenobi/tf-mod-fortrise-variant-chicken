using FortRise;

namespace TFModFortRiseVariantChicken
{
  public class TFModFortRiseVariantChickenSettings : ModuleSettings
  {
    public override void Create(ISettingsCreate settings)
    {
      settings.CreateOnOff("Variant activated even \n\nwhen variant is not selected", activated, (x) => activated = x);
      settings.CreateNumber("Chicken time (seconds)", chickenSeconds, (x) => chickenSeconds = x, 3, 30);
      settings.CreateOnOff("Clucks", clucks, (x) => clucks = x);
    }

    public bool activated { get; set; } = false;

    // Assez pour traverser l'arene et picorer quelqu'un, pas assez pour que la manche
    // s'eternise apres le dernier archer.
    public int chickenSeconds { get; set; } = 10;

    public bool clucks { get; set; } = true;
  }
}
