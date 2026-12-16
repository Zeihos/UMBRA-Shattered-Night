using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using UmbraShatteredNight.Content.Buffs;
using UmbraShatteredNight.Content.Systems;
namespace UmbraShatteredNight.Content.Projectiles;
public class ColossusEmberMinion : ModProjectile {
    public override void SetDefaults() {
        Projectile.width = 28; Projectile.height = 28;
        Projectile.friendly = true; Projectile.minion = true; Projectile.minionSlots = 1f;
        Projectile.DamageType = DamageClass.Summon; Projectile.penetrate = -1;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.timeLeft = 18000;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = 22;
    }
    public override bool? CanCutTiles() => false;
    public override bool MinionContactDamage() => true;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) { target.AddBuff(BuffID.OnFire3, 180); }
    public override void AI() {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead) { Projectile.Kill(); return; }
        if (!owner.HasBuff(ModContent.BuffType<ColossusMinionBuff>())) {
            Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 2;
        NPC target = UMBRAMinionTargeting.FindTarget(Projectile, owner, 650f);
        Vector2 destination = target != null ? target.Center : owner.Center + new Vector2(-48f * owner.direction, -65f);
        Vector2 delta = destination - Projectile.Center;
        float speed = target != null ? 15f : 10f;
        if (delta.LengthSquared() > 20f * 20f) Projectile.velocity = Vector2.Lerp(Projectile.velocity, delta.SafeNormalize(Vector2.Zero) * speed, .10f);
        else Projectile.velocity *= .89f;
        if (Projectile.owner == Main.myPlayer && Vector2.DistanceSquared(Projectile.Center, owner.Center) > 1500f * 1500f) {
            Projectile.Center = owner.Center; Projectile.netUpdate = true;
        }
        Projectile.rotation += .045f;
        Lighting.AddLight(Projectile.Center, .75f, .24f, .05f);
        if (!Main.dedServ && Main.rand.NextBool(9)) Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Torch);
    }
}
