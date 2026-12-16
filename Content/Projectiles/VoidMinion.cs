using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using UmbraShatteredNight.Content.Buffs;

namespace UmbraShatteredNight.Content.Projectiles;

/// <summary>
/// Basic UMBRA summon: respects the player's marked target, applies per-minion
/// hit immunity, and lets only its owner teleport the projectile when lost.
/// </summary>
public class VoidMinion : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.minion = true;
        Projectile.minionSlots = 1f;
        Projectile.DamageType = DamageClass.Summon;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 18000;
        // Contact damage should not steal shared NPC immunity from other
        // summons or melee weapons.
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 22;
    }

    public override bool? CanCutTiles() => false;
    public override bool MinionContactDamage() => true;

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead ||
            !owner.HasBuff(ModContent.BuffType<VoidMinionBuff>()))
        {
            Projectile.Kill();
            return;
        }

        Projectile.timeLeft = 2;
        NPC target = null;

        // Prioritise the owner's designated summon target when it is valid.
        if (owner.HasMinionAttackTargetNPC &&
            owner.MinionAttackTargetNPC >= 0 &&
            owner.MinionAttackTargetNPC < Main.maxNPCs)
        {
            NPC designated = Main.npc[owner.MinionAttackTargetNPC];
            if (designated.CanBeChasedBy(Projectile) &&
                Vector2.DistanceSquared(owner.Center, designated.Center) < 1000f * 1000f)
                target = designated;
        }

        if (target == null)
        {
            float nearestDistanceSq = 560f * 560f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(Projectile))
                    continue;

                float distanceSq = Vector2.DistanceSquared(Projectile.Center, npc.Center);
                if (distanceSq < nearestDistanceSq)
                {
                    nearestDistanceSq = distanceSq;
                    target = npc;
                }
            }
        }

        Vector2 destination = target != null ? target.Center :
            owner.Center + new Vector2(owner.direction * 48f, -58f);
        Vector2 offset = destination - Projectile.Center;
        float speed = target != null ? 10f : 8f;

        if (offset.LengthSquared() > 16f * 16f)
            Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                offset.SafeNormalize(Vector2.Zero) * speed, 0.09f);
        else
            Projectile.velocity *= 0.9f;

        // Never let a remote client force its own teleport for someone
        // else's minion. The owner transmits the updated position.
        if (Projectile.owner == Main.myPlayer &&
            Vector2.DistanceSquared(Projectile.Center, owner.Center) > 1600f * 1600f)
        {
            Projectile.Center = owner.Center;
            Projectile.netUpdate = true;
        }

        Projectile.rotation += 0.06f;
        Lighting.AddLight(Projectile.Center, 0.18f, 0.04f, 0.28f);
    }
}
