using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantChicken
{
  /// <summary>
  /// L'archer tue, devenu poulet. Il court, saute, bat des ailes, et picore : un coup
  /// de bec qui tue un archer le fait redevenir archer, a la place du poulet.
  ///
  /// Ce n'est PAS un Player : un poulet ne compte pas dans Level.LivingPlayers, donc
  /// la regle de fin de manche du jeu continue de ne voir que les vrais archers. Voir
  /// ChickenRules pour la facon dont la manche attend les poulets.
  /// </summary>
  internal class Chicken : Actor
  {
    // Physique, par image a 60 i/s. L'archer saute a -3.2 et tombe a 2.8 au plus :
    // le poulet saute un peu moins haut et plane quand on tient le saut.
    private const float Gravity = 0.28f;
    private const float MaxFall = 2.8f;
    private const float GlideFall = 0.8f;
    private const float RunSpeed = 1.4f;
    private const float GroundAccel = 0.3f;
    private const float AirAccel = 0.15f;
    private const float JumpSpeed = -3.0f;
    private const float FlapSpeed = -2.1f;
    private const int MaxFlaps = 3;

    private const float DashSpeed = 3.4f;
    private const int DashFrames = 8;
    private const int DashCooldown = 45;

    private const int PeckFrames = 14;
    private const int PeckCooldown = 22;
    // Le bec ne blesse que pendant le coup vers l'avant, pas pendant la remontee.
    private const int PeckHitFrom = 3;
    private const int PeckHitTo = 10;

    // Protection d'apparition : la fleche qui a tue l'archer est encore la.
    private const int SpawnGuardFrames = 30;
    private const int WarnFrames = 120;

    private const int FrameSize = 12;

    // Le coup de bec en cours : ChickenRules le laisse vivre si ce coup est le kill
    // final du match, puisque c'est lui qui va redevenir archer.
    public static Chicken Pecking;

    public readonly int PlayerIndex;

    private Vector2 speed;
    private Facing facing = Facing.Right;
    private int flapsLeft;
    private float flapAnim;
    private float peckTimer;
    private float peckCooldown;
    private float dashTimer;
    private float dashCooldown;
    private float lifeFrames;
    private readonly float lifeMax;
    private float guardFrames = SpawnGuardFrames;
    private float walkAnim;
    private float cluckIn;
    private bool gone;

    private readonly Color scarf;
    private readonly Allegiance team;

    public bool Gone => gone;

    public Chicken(int playerIndex, Vector2 position, float seconds, Allegiance team) : base(position)
    {
      PlayerIndex = playerIndex;
      this.team = team;
      Collider = new WrapHitbox(8f, 9f, -4f, -9f);
      ScreenWrap = true;
      Depth = -99; // juste devant les archers (-100 derriere), derriere rien d'autre
      lifeMax = lifeFrames = Math.Max(1f, seconds) * 60f;
      scarf = ArcherData.GetColorA(playerIndex, team);
      cluckIn = Calc.Random.Range(40f, 80f);
      speed = new Vector2(0f, -2f); // petit bond en sortant du cadavre
    }

    public override void Added()
    {
      base.Added();
      ChickenRules.Track(this);
      UnstickFromSolids();
      ChickenSounds.Play(ChickenSounds.Squawk, X, 1f);
      Feathers.Burst(Level, Position - Vector2.UnitY * 5f, 10, scarf);
    }

    public override void Update()
    {
      base.Update();
      if (gone || Level == null)
      {
        return;
      }

      float dt = Engine.TimeMult;
      InputState input = ReadInput();

      lifeFrames -= dt;
      if (lifeFrames <= 0f)
      {
        Vanish(false);
        return;
      }

      if (guardFrames > 0f)
      {
        guardFrames -= dt;
      }

      Move(input, dt);

      if (CheckDanger())
      {
        return;
      }

      Peck(input, dt);
      Cluck(dt);
    }

    private InputState ReadInput()
    {
      try
      {
        PlayerInput pi = TFGame.PlayerInputs[PlayerIndex];
        return pi != null ? pi.GetState() : default;
      }
      catch (Exception)
      {
        return default;
      }
    }

    private void Move(InputState input, float dt)
    {
      bool onGround = CheckBelow();
      if (onGround)
      {
        flapsLeft = MaxFlaps;
      }

      if (input.MoveX != 0 && peckTimer <= 0f)
      {
        facing = (Facing)input.MoveX;
      }

      if (dashCooldown > 0f)
      {
        dashCooldown -= dt;
      }

      if (dashTimer > 0f)
      {
        dashTimer -= dt;
        speed.X = (int)facing * DashSpeed;
        speed.Y = 0f;
      }
      else
      {
        // Un poulet qui picore plante les pattes : pas de glissade pendant le coup.
        float target = peckTimer > 0f ? 0f : input.MoveX * RunSpeed;
        speed.X = Calc.Approach(speed.X, target, (onGround ? GroundAccel : AirAccel) * dt);

        if (input.JumpPressed)
        {
          if (onGround)
          {
            speed.Y = JumpSpeed;
            ChickenSounds.MaybeCluck(X, 0.4f);
          }
          else if (flapsLeft > 0)
          {
            flapsLeft--;
            speed.Y = FlapSpeed;
            flapAnim = 10f;
            Feathers.Burst(Level, Position - Vector2.UnitY * 4f, 1, Color.White);
          }
        }

        float maxFall = input.JumpCheck && speed.Y > 0f ? GlideFall : MaxFall;
        speed.Y = Math.Min(speed.Y + Gravity * dt, maxFall);

        if (input.DodgePressed && dashCooldown <= 0f)
        {
          dashTimer = DashFrames;
          dashCooldown = DashCooldown;
          ChickenSounds.Play(ChickenSounds.Cluck(), X, 0.8f);
          Feathers.Burst(Level, Position - Vector2.UnitY * 4f, 3, Color.White);
        }
      }

      if (flapAnim > 0f)
      {
        flapAnim -= dt;
      }

      MoveH(speed.X * dt, _ => speed.X = 0f);
      MoveV(speed.Y * dt, _ => speed.Y = 0f);

      if (Math.Abs(speed.X) > 0.3f && CheckBelow())
      {
        walkAnim += dt;
      }
      else
      {
        walkAnim = 0f;
      }
    }

    /// <summary>
    /// Une fleche en vol ou un archer qui lui retombe dessus : le poulet part en
    /// plumes. Rend vrai s'il est mort.
    /// </summary>
    private bool CheckDanger()
    {
      if (guardFrames > 0f)
      {
        return false;
      }

      foreach (Entity e in Level[GameTags.Arrow])
      {
        if (e is Arrow arrow && IsFlying(arrow) && CollideCheck(arrow))
        {
          Vanish(true);
          return true;
        }
      }

      foreach (Entity e in Level[GameTags.Player])
      {
        // Ecrase comme on ecrase un archer : en tombant, les pieds au-dessus de lui.
        if (e is Player p && !p.Dead && p.Speed.Y > 0f && p.Bottom <= Top + 5f && CollideCheck(p))
        {
          p.Speed.Y = -2.6f;
          Vanish(true);
          return true;
        }
      }

      return false;
    }

    private static bool IsFlying(Arrow arrow)
    {
      return arrow.State == Arrow.ArrowStates.Shooting
          || arrow.State == Arrow.ArrowStates.Drilling
          || arrow.State == Arrow.ArrowStates.Gravity;
    }

    private void Peck(InputState input, float dt)
    {
      if (peckCooldown > 0f)
      {
        peckCooldown -= dt;
      }

      if (peckTimer <= 0f)
      {
        if (input.ShootPressed && peckCooldown <= 0f)
        {
          peckTimer = PeckFrames;
          peckCooldown = PeckCooldown;
          ChickenSounds.Play(ChickenSounds.Peck, X, 1f);
        }
        return;
      }

      peckTimer -= dt;
      float done = PeckFrames - peckTimer;
      if (done < PeckHitFrom || done > PeckHitTo)
      {
        return;
      }

      // Le bec depasse de 8 pixels devant le poulet, a hauteur de tibia d'archer.
      float left = facing == Facing.Right ? X + 2f : X - 10f;
      var beak = new Rectangle((int)left, (int)(Y - 11f), 8, 10);

      foreach (Entity e in Level[GameTags.Player])
      {
        if (!(e is Player p) || p.Dead || p.PlayerIndex == PlayerIndex || !p.CanHurt)
        {
          continue;
        }

        if (Level.Session.MatchSettings.TeamMode && p.Allegiance == team)
        {
          continue; // on ne picore pas ses coequipiers
        }

        if (!Overlaps(beak, p))
        {
          continue;
        }

        peckTimer = 0f;
        Pecking = this;
        try
        {
          p.Hurt(DeathCause.JumpedOn, Position, PlayerIndex, null);
        }
        finally
        {
          Pecking = null;
        }

        // Un bouclier encaisse le coup : l'archer vit, le poulet reste poulet.
        if (p.Dead)
        {
          TurnBackIntoArcher();
        }
        return;
      }
    }

    private static bool Overlaps(Rectangle r, Player p)
    {
      return p.Right > r.Left && p.Left < r.Right && p.Bottom > r.Top && p.Top < r.Bottom;
    }

    private void Cluck(float dt)
    {
      cluckIn -= dt;
      if (cluckIn <= 0f)
      {
        cluckIn = Calc.Random.Range(70f, 130f);
        ChickenSounds.Play(ChickenSounds.Cluck(), X, 0.45f);
      }
    }

    /// <summary>
    /// Le poulet a tue : l'archer revient a sa place. flash a FAUX puis Flash(n) :
    /// Player(..., flash: true) clignote sans fin, et un archer qui clignote ne peut
    /// plus etre blesse (voir la reapparition dans Juggernaut).
    /// </summary>
    private void TurnBackIntoArcher()
    {
      if (gone)
      {
        return;
      }

      Level level = Level;
      Session session = level.Session;
      try
      {
        Allegiance allegiance = session.MatchSettings.GetPlayerAllegiance(PlayerIndex);
        var player = new Player(PlayerIndex, FreeSpotForArcher(), allegiance, allegiance,
            session.GetPlayerInventory(PlayerIndex), session.GetSpawnHatState(PlayerIndex),
            false, false, true);
        player.Flash(60);
        level.Add(player);
        // Le jeu ne lance le compte a rebours de l'etiquette du nom qu'a l'intro de la
        // manche (VersusStart) : sans cet appel, un archer recree en pleine manche
        // garde son nom au-dessus de la tete jusqu'a la fin.
        player.Indicator?.OnIntroStart(true);
        Logger.Info($"[Chicken] le poulet {PlayerIndex} redevient archer");
      }
      catch (Exception e)
      {
        Logger.Info($"[Chicken] retour en archer impossible : {e.Message}");
      }

      ChickenSounds.Play(ChickenSounds.Squawk, X, 1f);
      Feathers.Burst(level, Position - Vector2.UnitY * 6f, 14, scarf);
      gone = true;
      RemoveSelf();
    }

    /// <summary>
    /// L'archer (8x14) est plus haut que le poulet (8x9) : sous un plafond bas, il
    /// naitrait dans la pierre. On cherche une place libre autour, sinon tant pis.
    /// </summary>
    private Vector2 FreeSpotForArcher()
    {
      Collider saved = Collider;
      Collider = new WrapHitbox(8f, 14f, -4f, -6f);
      Vector2 at = Position - Vector2.UnitY * 8f;
      Vector2 found = at;
      try
      {
        for (int dy = 0; dy <= 8; dy++)
        {
          if (!CollideCheck(GameTags.Solid, at + Vector2.UnitY * dy))
          {
            found = at + Vector2.UnitY * dy;
            break;
          }
          if (!CollideCheck(GameTags.Solid, at - Vector2.UnitY * dy))
          {
            found = at - Vector2.UnitY * dy;
            break;
          }
        }
      }
      finally
      {
        Collider = saved;
      }
      return found;
    }

    /// <summary>
    /// Le cadavre peut etre colle a un mur : on remonte le poulet jusqu'a une place
    /// libre, sans quoi il resterait coince dans la pierre.
    /// </summary>
    private void UnstickFromSolids()
    {
      for (int i = 0; i < 16 && CollideCheck(GameTags.Solid); i++)
      {
        Y -= 1f;
      }
    }

    /// <summary>Plumes et disparition. <paramref name="killed"/> : abattu, pas expire.</summary>
    public void Vanish(bool killed)
    {
      if (gone)
      {
        return;
      }

      gone = true;
      if (killed)
      {
        ChickenSounds.Play(ChickenSounds.Death, X, 1f);
        Feathers.Burst(Level, Position - Vector2.UnitY * 5f, 16, scarf);
      }
      else
      {
        Feathers.Burst(Level, Position - Vector2.UnitY * 5f, 8, scarf);
      }
      RemoveSelf();
    }

    public override void DoWrapRender()
    {
      // Clignote a l'apparition et pendant les deux dernieres secondes.
      bool blinking = guardFrames > 0f || lifeFrames < WarnFrames;
      if (blinking && (int)(lifeFrames / 4f) % 2 == 0)
      {
        return;
      }

      Subtexture sheet = TextureRegistry.Sheet;
      Subtexture mask = TextureRegistry.Scarf;
      if (sheet == null)
      {
        return;
      }

      int frame = CurrentFrame();
      var src = new Rectangle(frame * FrameSize, 0, FrameSize, FrameSize);
      var at = new Vector2((float)Math.Floor(X), (float)Math.Floor(Y));
      var origin = new Vector2(FrameSize / 2f, FrameSize);
      SpriteEffects flip = facing == Facing.Left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

      Draw.SpriteBatch.Draw(sheet.Texture2D, at, InAtlas(sheet, src), Color.White, 0f, origin, 1f, flip, 0f);
      if (mask != null)
      {
        Draw.SpriteBatch.Draw(mask.Texture2D, at, InAtlas(mask, src), scarf, 0f, origin, 1f, flip, 0f);
      }

      // Le temps qui reste, en barre fine au-dessus de la tete.
      float left = lifeFrames / lifeMax;
      Draw.Rect(at.X - 5f, at.Y - 15f, 10f, 1f, Color.Black * 0.6f);
      Draw.Rect(at.X - 5f, at.Y - 15f, 10f * left, 1f, scarf);
    }

    /// <summary>
    /// FortRise range nos images dans un atlas : l'image voulue est decalee de la
    /// place de la planche dans cet atlas.
    /// </summary>
    private static Rectangle InAtlas(Subtexture sub, Rectangle src)
    {
      return new Rectangle(sub.Rect.X + src.X, sub.Rect.Y + src.Y, src.Width, src.Height);
    }

    private int CurrentFrame()
    {
      if (peckTimer > 0f)
      {
        return 3;
      }
      if (!CheckBelow())
      {
        return flapAnim > 0f || speed.Y < 0f ? 4 : 5;
      }
      if (walkAnim > 0f)
      {
        return ((int)(walkAnim / 5f) % 2) + 1;
      }
      return 0;
    }
  }
}
