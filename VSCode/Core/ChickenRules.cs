using System;
using System.Collections.Generic;
using FortRise;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantChicken
{
  /// <summary>
  /// Quand un archer meurt, un poulet sort de son cadavre ; et la manche attend que
  /// tous les poulets aient fini avant de se terminer.
  ///
  /// La manche du jeu se termine quand <c>Level.Ending</c> ET <c>Level.CanEnd</c> sont
  /// vrais. Ending passe a vrai des qu'il ne reste qu'un archer : on n'y touche pas.
  /// On tient seulement CanEnd a faux tant qu'un poulet court encore - c'est le levier
  /// que le jeu lui-meme utilise pour ses cinematiques.
  ///
  /// Le kill FINAL du match (ralenti, projecteur) reste definitif : pas de poulet pour
  /// la victime, et les poulets encore en vie s'envolent. Sans ca, un poulet pouvait
  /// picorer le vainqueur en plein ralenti de victoire.
  /// </summary>
  public class ChickenRules : IHookable
  {
    private static readonly List<Chicken> alive = new List<Chicken>();

    // Le niveau dont on tient CanEnd a faux. On ne rend CanEnd qu'a CELUI-LA, et
    // seulement si c'est nous qui l'avions pris.
    private static Level blocked;

    public static void Load(IHarmony harmony)
    {
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Session), nameof(Session.OnPlayerDeath)),
          postfix: new HarmonyMethod(OnPlayerDeath_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Level), nameof(Level.Update)),
          postfix: new HarmonyMethod(LevelUpdate_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Session), nameof(Session.StartRound)),
          postfix: new HarmonyMethod(StartRound_patch)
      );
    }

    internal static void Track(Chicken chicken)
    {
      if (!alive.Contains(chicken))
      {
        alive.Add(chicken);
      }
    }

    /// <summary>
    /// Les poulets de la manche precedente ne sont jamais retires proprement : Monocle
    /// ne rappelle pas Removed a la fin d'une scene. On repart donc de zero.
    /// </summary>
    public static void StartRound_patch()
    {
      alive.Clear();
      blocked = null;
    }

    /// <summary>
    /// Les modes dont on connait la regle de fin. Compare sur le NOM : les modes des
    /// autres mods (foot, drapeau, reapparition) ont leur propre fin, et un poulet y
    /// casserait la regle.
    /// </summary>
    private static bool SupportedMode(Session session)
    {
      string mode = session.MatchSettings.Mode.ToString();
      return mode == "LastManStanding" || mode == "HeadHunters" || mode == "TeamDeathmatch";
    }

    public static void OnPlayerDeath_patch(Session __instance, Player player, int playerIndex, Vector2 position)
    {
      try
      {
        Session session = __instance;
        Level level = session.CurrentLevel;
        if (level == null || !TFModFortRiseVariantChickenModule.Activated() || !SupportedMode(session))
        {
          return;
        }

        if (WasFinalKill(session))
        {
          ScatterAll(level);
          return;
        }

        Allegiance team = session.MatchSettings.GetPlayerAllegiance(playerIndex);
        float seconds = TFModFortRiseVariantChickenModule.Settings.chickenSeconds;
        // Les pieds de l'archer sont 8 pixels sous sa position ; le poulet s'y pose.
        level.Add(new Chicken(playerIndex, position + Vector2.UnitY * 8f, seconds, team));
      }
      catch (Exception e)
      {
        Logger.Info($"[Chicken] poulet impossible : {e.Message}");
      }
    }

    /// <summary>
    /// Le champ prive <c>wasFinalKill</c> des trois regles de manche versus. Il vient
    /// d'etre pose par la regle, qui passe AVANT ce postfix.
    /// </summary>
    private static bool WasFinalKill(Session session)
    {
      try
      {
        object value = Traverse.Create(session.RoundLogic).Field("wasFinalKill").GetValue();
        return value is bool b && b;
      }
      catch (Exception)
      {
        return false;
      }
    }

    private static void ScatterAll(Level level)
    {
      foreach (Chicken c in alive.ToArray())
      {
        // Le poulet qui vient de porter le coup final redevient archer juste apres.
        if (c != Chicken.Pecking && c.Level == level)
        {
          c.Vanish(false);
        }
      }
    }

    public static void LevelUpdate_patch(Level __instance)
    {
      Level level = __instance;
      alive.RemoveAll(c => c.Gone || c.Level != level);

      if (alive.Count > 0)
      {
        level.CanEnd = false;
        blocked = level;
      }
      else if (blocked == level)
      {
        level.CanEnd = true;
        blocked = null;
      }
    }
  }
}
