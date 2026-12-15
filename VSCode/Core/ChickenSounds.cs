using System;
using System.IO;
using FortRise;
using Microsoft.Xna.Framework.Audio;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantChicken
{
  /// <summary>
  /// Les cris du poulet, lus dans Content/SFX du mod.
  ///
  /// Charges a la premiere utilisation, pas au demarrage : a ce moment-la le moteur
  /// audio existe forcement, et un mod dont on ne coche jamais la variante ne lit rien.
  /// </summary>
  internal static class ChickenSounds
  {
    public static SoundEffect Peck;
    public static SoundEffect Squawk;
    public static SoundEffect Death;
    private static SoundEffect[] clucks = new SoundEffect[0];
    private static bool loaded;

    public static void EnsureLoaded()
    {
      if (loaded)
      {
        return;
      }
      loaded = true;

      IModContent content = TFModFortRiseVariantChickenModule.Instance.ModContent;
      Peck = Load(content, "peck.wav");
      Squawk = Load(content, "squawk.wav");
      Death = Load(content, "death.wav");
      clucks = new[] { Load(content, "cluck1.wav"), Load(content, "cluck2.wav"), Load(content, "cluck3.wav") };
    }

    private static SoundEffect Load(IModContent content, string name)
    {
      try
      {
        if (!content.TryGetResource("Content/SFX/" + name, out IResourceInfo res))
        {
          Logger.Info($"[Sons] {name} introuvable");
          return null;
        }

        using (Stream stream = res.Stream)
        using (var ms = new MemoryStream())
        {
          stream.CopyTo(ms);
          ms.Position = 0;
          return SoundEffect.FromStream(ms);
        }
      }
      catch (Exception e)
      {
        Logger.Info($"[Sons] {name} illisible : {e.Message}");
        return null;
      }
    }

    public static SoundEffect Cluck()
    {
      EnsureLoaded();
      return clucks.Length == 0 ? null : clucks[Calc.Random.Next(clucks.Length)];
    }

    /// <summary>Un caquetement, une fois sur deux, pour ne pas en faire une mitraillette.</summary>
    public static void MaybeCluck(float x, float volume)
    {
      if (Calc.Random.Chance(0.5f))
      {
        Play(Cluck(), x, volume);
      }
    }

    /// <summary>
    /// Joue un son place a gauche ou a droite selon <paramref name="x"/>, avec une
    /// hauteur qui varie un peu : dix caquetements identiques sonnent comme un disque
    /// raye.
    /// </summary>
    public static void Play(SoundEffect sound, float x, float volume)
    {
      EnsureLoaded();
      if (sound == null || !TFModFortRiseVariantChickenModule.Settings.clucks || Audio.MasterVolume <= 0f)
      {
        return;
      }

      try
      {
        float pan = MathHelperClamp((x - 160f) / 160f * 0.6f);
        float pitch = Calc.Random.Range(-0.12f, 0.24f);
        sound.Play(Audio.MasterVolume * volume, pitch, pan);
      }
      catch (Exception e)
      {
        Logger.Info($"[Sons] lecture impossible : {e.Message}");
      }
    }

    private static float MathHelperClamp(float v)
    {
      return Math.Max(-1f, Math.Min(1f, v));
    }
  }
}
