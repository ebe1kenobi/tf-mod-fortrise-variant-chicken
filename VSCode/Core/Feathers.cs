using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantChicken
{
  /// <summary>
  /// Une plume : jaillit, ralentit, puis descend en se balancant. Deux pixels, blanche
  /// ou a la couleur de l'echarpe du poulet.
  /// </summary>
  internal class Feathers : Entity
  {
    private Vector2 speed;
    private float life;
    private readonly float swayPhase;
    private readonly Color color;

    private Feathers(Vector2 position, Color color) : base(position, 0)
    {
      Depth = -101;
      this.color = color;
      speed = new Vector2(Calc.Random.Range(-1.6f, 3.2f), Calc.Random.Range(-2.4f, 2f));
      life = Calc.Random.Range(40f, 40f);
      swayPhase = Calc.Random.Range(0f, MathHelper.TwoPi);
    }

    /// <summary>
    /// Une gerbe de plumes, surtout blanches, quelques-unes a la couleur du joueur.
    /// </summary>
    public static void Burst(Level level, Vector2 at, int count, Color tint)
    {
      if (level == null)
      {
        return;
      }

      for (int i = 0; i < count; i++)
      {
        Color c = i % 3 == 2 ? tint : (i % 2 == 0 ? Color.White : new Color(214, 206, 196));
        level.Add(new Feathers(at + Calc.Random.Range(new Vector2(-3f, -3f), new Vector2(6f, 6f)), c));
      }
    }

    public override void Update()
    {
      base.Update();
      float dt = Engine.TimeMult;
      life -= dt;
      if (life <= 0f)
      {
        RemoveSelf();
        return;
      }

      // Freinee par l'air, puis tombe lentement en zigzag.
      speed.X = Calc.Approach(speed.X, 0f, 0.08f * dt);
      speed.Y = Calc.Approach(speed.Y, 0.35f, 0.1f * dt);
      float sway = (float)System.Math.Sin(life * 0.15f + swayPhase) * 0.35f;
      Position += new Vector2(speed.X + sway, speed.Y) * dt;
    }

    public override void Render()
    {
      float alpha = MathHelper.Clamp(life / 15f, 0f, 1f);
      Draw.Rect((float)System.Math.Floor(X), (float)System.Math.Floor(Y), 2f, 1f, color * alpha);
    }
  }
}
