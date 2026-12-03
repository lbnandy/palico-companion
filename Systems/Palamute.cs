using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace PalicoCompanion.Systems;

public sealed class PalamuteSaddle : ModItem
{
    public override string Texture => "PalicoCompanion/Assets/Palamute/Saddle";

    public override void SetDefaults()
    {
        Item.CloneDefaults(ItemID.SlimySaddle);
        Item.UseSound = null;
        Item.mountType = ModContent.MountType<Palamute>();
        Item.buffType = ModContent.BuffType<PalamuteRide>();
        Item.width = Item.height = 32;
        Item.value = Item.buyPrice(gold: 5);
    }
}

public sealed class PalamuteRide : ModBuff
{
    public override string Texture => "PalicoCompanion/Assets/Palamute/Buff";

    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        player.mount.SetMount(ModContent.MountType<Palamute>(), player);
        player.buffTime[buffIndex] = 10;
    }
}

// Both riders use the same poses and advance the stride by distance travelled.
internal sealed class PalamuteGait
{
    internal const int Frames = 11;
    private float stride;

    internal int Step(Vector2 velocity, bool airborne, bool petting)
    {
        float speed = Math.Abs(velocity.X);
        if (airborne) return velocity.Y < 0 ? 7 : 8;
        if (petting) return 10;
        if (speed < .35f) {
            stride = 0;
            return 0;
        }
        stride = (stride + speed / 30f) % 6f;
        return 1 + (int)stride;
    }
}

public sealed class Palamute : ModMount
{
    internal const string Art = "PalicoCompanion/Assets/Palamute/";
    public override string Texture => Art + "Palamute";

    public override void SetStaticDefaults()
    {
        MountData.buff = ModContent.BuffType<PalamuteRide>();
        MountData.spawnDust = DustID.Cloud;
        MountData.runSpeed = MountData.dashSpeed = 10f;
        MountData.acceleration = .25f;
        MountData.jumpHeight = 12;
        MountData.jumpSpeed = 5.5f;
        MountData.fallDamage = .5f;
        MountData.heightBoost = 14;
        MountData.bodyFrame = 3;
        MountData.totalFrames = PalamuteGait.Frames;
        MountData.playerYOffsets = new[] { 12,12,10,8,8,10,12,10,12,12,14 };
        MountData.xOffset = 8;
        MountData.yOffset = -2;
        MountData.playerHeadOffset = 14;
        if (!Main.dedServ) {
            MountData.textureWidth = MountData.backTexture.Width();
            MountData.textureHeight = MountData.backTexture.Height();
        }
    }

    public override void UpdateEffects(Player player) => player.GetJumpState(ExtraJump.BasiliskMount).Enable();

    static readonly SoundStyle Bark = new("Terraria/Sounds/Custom/player_hit_dog") { Volume = .5f };

    public override void SetMount(Player player, ref bool skipDust)
    {
        player.mount._mountSpecificData = new PalamuteGait();
        if (!Main.dedServ)
            SoundEngine.PlaySound(ModContent.HasAsset(Bark.SoundPath) ? Bark : SoundID.Item25, player.Center);
    }

    public override bool UpdateFrame(Player player, int state, Vector2 velocity)
    {
        var gait = (PalamuteGait)(player.mount._mountSpecificData ??= new PalamuteGait());
        player.mount._frameState = state;
        player.mount._frame = PalamutePounce.InPouncePose(player) ? 9 : gait.Step(velocity, state == Mount.FrameInAir || state == Mount.FrameFlying, false);
        return false;
    }

    // Top-left of the forward paw in each 48 x 32 artist frame. The other paw is four pixels behind it.
    static readonly Point[] riderPaws = {
        new(22,16), new(22,16), new(22,15), new(22,14), new(22,14), new(22,15),
        new(22,16), new(22,15), new(22,16), new(23,16), new(21,17)
    };
    static readonly Vector2 riderOrigin = new(48,62);

    internal static Vector2 RiderHandOffset(int frame, bool offHand)
    {
        var point = riderPaws[frame].ToVector2() + Vector2.One;
        if (!offHand) point.X -= 4;
        return point * 2 - riderOrigin;
    }

    internal static bool UsesGroundBody(int pose) =>
        pose is >= CompanionSpriteLayout.WorkWindup and <= CompanionSpriteLayout.WorkRecover ||
        pose is >= CompanionSpriteLayout.Swing0 and < CompanionSpriteLayout.Swing0 + CompanionSpriteLayout.SwingFrames;

    // The forward paw at (22,16) on the idle rider sheet aligns with (18,21) on the ground grid.
    internal static Vector2 BodyOffset(int frame, int direction)
    {
        Vector2 offset = (riderPaws[frame].ToVector2() - new Vector2(18, 21) + CompanionSpriteLayout.Origin)
            * CompanionSpriteLayout.Scale - riderOrigin;
        return new Vector2(offset.X * direction, offset.Y);
    }

    internal static void DrawDog(SpriteBatch batch, Vector2 feet, int frame, int direction, Color light)
    {
        var texture = ModContent.Request<Texture2D>(Art + "Palamute_Back").Value;
        var flip = direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        new DrawData(texture, feet, texture.Frame(1, PalamuteGait.Frames, 0, frame), light, 0, riderOrigin, 1f, flip).Draw(batch);
    }

    internal static void DrawRider(SpriteBatch batch, Vector2 feet, int frame, int direction, Color light, int pose, bool closed)
    {
        var flip = direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var bodyFeet = feet + BodyOffset(frame, direction);
        void DrawPose(int row) {
            var source = new Rectangle(0, row * CompanionSprite.Height, CompanionSprite.Width, CompanionSprite.Height);
            CompanionDye.Draw(batch, new DrawData(CompanionSprite.RiderPoses, bodyFeet, source, light, 0,
                CompanionSpriteLayout.Origin, CompanionSpriteLayout.Scale, flip));
        }

        if (UsesGroundBody(pose)) {
            DrawPose(CompanionSpriteLayout.Frames + frame);
            DrawPose(pose);
            if (closed) CompanionFace.Draw(batch, bodyFeet, pose, direction, light);
            return;
        }

        bool blink = closed || pose is CompanionSpriteLayout.Blink or CompanionSpriteLayout.RestBlink;
        bool ears = pose is CompanionSpriteLayout.Breathe or CompanionSpriteLayout.RestBlink;
        if (frame == 0 && (ears || blink)) {
            DrawPose(ears && blink ? CompanionSpriteLayout.RestBlink : ears ? CompanionSpriteLayout.Breathe : CompanionSpriteLayout.Blink);
            return;
        }

        var texture = CompanionSprite.Rider;
        var row = texture.Frame(1, PalamuteGait.Frames, 0, frame);
        CompanionDye.Draw(batch, new DrawData(texture, feet, row, light, 0, riderOrigin, 1f, flip));
        if (blink) CompanionFace.Draw(batch, bodyFeet, CompanionSpriteLayout.Idle, direction, light);
    }

    internal static void DrawRiderPaws(SpriteBatch batch, Vector2 feet, int frame, int direction, Color light)
    {
        var texture = CompanionSprite.Rider;
        var row = texture.Frame(1, PalamuteGait.Frames, 0, frame);
        for (int i = 0; i < 2; i++) {
            var center = RiderHandOffset(frame, i != 0);
            var topLeft = (center + riderOrigin - new Vector2(2)).ToPoint();
            var source = new Rectangle(topLeft.X, row.Y + topLeft.Y, 4, 4);
            if (direction < 0) center.X = -center.X;
            var flip = direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            CompanionDye.Draw(batch, new DrawData(texture, feet + center, source, light, 0, new Vector2(2), 1f, flip));
        }
    }
}
