using Microsoft.Xna.Framework;
using Terraria.Graphics.Shaders;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class PalamutePounce : ModPlayer
{
    const float LaunchSpeed = 16f;
    const int Recovery = 20;
    static ModKeybind pounceKey;
    int direction, cooldown, effectDirection;
    bool launching;

    public override void Load()
    {
        pounceKey = KeybindLoader.RegisterKeybind(Mod, "PalamutePounce", Keys.None);
        On_Player.KeyDoubleTap += OnDoubleTap;
    }

    public override void Unload()
    {
        On_Player.KeyDoubleTap -= OnDoubleTap;
        pounceKey = null;
    }

    static void OnDoubleTap(On_Player.orig_KeyDoubleTap orig, Player player, int keyDir)
    {
        orig(player, keyDir);
        if (keyDir == 2 || keyDir == 3)
            player.GetModPlayer<PalamutePounce>().Start(keyDir == 2 ? 1 : -1);
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (pounceKey.JustPressed)
            Start(Player.controlLeft == Player.controlRight ? Player.direction : Player.controlLeft ? -1 : 1);
    }

    bool CanPounce => Player.mount.Active && Player.mount.Type == ModContent.MountType<Palamute>()
        && !Player.dead && !Player.CCed && !Player.tongued && !Player.shimmering && Player.grappling[0] < 0;

    void Start(int facing)
    {
        if (Player.whoAmI != Main.myPlayer || direction != 0 || cooldown > 0 || !CanPounce) return;
        direction = facing;
        launching = true;
    }

    public override void PreUpdateMovement()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        if (cooldown > 0) cooldown--;
        if (direction == 0) return;

        bool reverse = direction > 0 ? Player.controlLeft : Player.controlRight;
        float speed = Player.velocity.X * direction;
        float runSpeed = Player.mount.Active ? Player.mount.RunSpeed : 0f;
        if (!CanPounce || reverse || (!launching && speed <= runSpeed)) {
            if (CanPounce && reverse) Player.velocity.X *= .3f;
            direction = 0;
            launching = false;
            cooldown = Recovery;
            SyncPounce();
            return;
        }

        if (launching) {
            launching = false;
            Player.velocity.X = direction * LaunchSpeed;
            Vector2 down = Vector2.UnitY * Player.gravDir;
            if (Player.velocity.Y * Player.gravDir >= 0f &&
                Collision.TileCollision(Player.position, down, Player.width, Player.height,
                    Player.controlDown, Player.controlDown, (int)Player.gravDir).Y == 0f)
                Player.velocity.Y = -4f * Player.gravDir;
            else if (Player.velocity.Y * Player.gravDir > 0f)
                Player.velocity.Y *= .5f;
            Player.ChangeDir(direction);
            SyncPounce();
        } else {
            Player.velocity.X *= speed > 12f ? .992f : .96f;
        }

        // Include the dog's head and the ground covered before the next player update.
        Rectangle reach = Player.Hitbox;
        int forward = 22 + (int)System.Math.Abs(Player.velocity.X);
        reach.Inflate(0, 3);
        if (direction < 0) reach.X -= forward;
        reach.Width += forward;
        Player.CollideWithNPCs(reach, Player.GetTotalDamage(DamageClass.Summon).ApplyTo(32f),
            6f, 20, 10, DamageClass.Summon);
    }

    void SyncPounce()
    {
        SetEffectDirection(direction);
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        NetMessage.SendData(MessageID.PlayerControls, number: Player.whoAmI);
        CompanionNetwork.SendPounce(Player.whoAmI, direction);
    }

    internal void SetEffectDirection(int facing) => effectDirection = facing;

    public override void FrameEffects()
    {
        if (effectDirection != 0 && Player.mount.Active && Player.mount.Type == ModContent.MountType<Palamute>())
            Player.armorEffectDrawShadow = true;
    }

    public override void PostUpdate()
    {
        if (effectDirection == 0) return;
        if (!Player.mount.Active || Player.mount.Type != ModContent.MountType<Palamute>()) {
            effectDirection = 0;
            return;
        }

        Lighting.AddLight(Player.Center, .5f, .1f, .6f);
        var dye = GameShaders.Armor.GetSecondaryShader(Player.cMount, Player);
        // The inner edge of the spark cloud meets the muzzle on the pounce frame.
        Vector2 muzzle = Player.Center + new Vector2(Player.direction * 36f, 5f + Player.gfxOffY);
        const int width = 20, height = 26;
        Vector2 front = muzzle + new Vector2(Player.direction < 0 ? -width : 0, -height / 2);
        for (int i = 0; i < 8; i++) {
            var spark = Dust.NewDustDirect(front, width, height, DustID.SparkForLightDisc, Alpha: 100);
            spark.velocity *= 1.5f;
            spark.velocity.X += effectDirection * 1.5f;
            spark.scale *= 1f + Main.rand.Next(40) * .01f;
            spark.fadeIn = .5f + Main.rand.Next(20) * .01f;
            spark.noGravity = true;
            float tint = Main.rand.NextFloat();
            spark.color = Color.Lerp(new Color(.9f, .7f, 1f), Color.White, tint * tint * tint);
            spark.shader = dye;
        }
    }

    internal static bool InPouncePose(Player player) =>
        player.GetModPlayer<PalamutePounce>().effectDirection != 0;
}
