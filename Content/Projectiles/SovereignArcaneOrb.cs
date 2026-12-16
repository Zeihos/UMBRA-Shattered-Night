using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace UmbraShatteredNight.Content.Projectiles;

/// <summary>
/// Owner-authoritative homing orb. Remote peers and the dedicated server
/// receive movement updates instead of calculating potentially different
/// targets from their local NPC positions.
/// </summary>
public class SovereignArcaneOrb : ModProjectile
{
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 7;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = 18;
        Projectile.height = 18;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 2;
        Projectile.timeLeft = 150;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 20;
    }

    public override void AI()
    {
        Projectile.rotation += 0.2f;
        Lighting.AddLight(Projectile.Center, 0.4f, 0.18f, 0.75f);

        // In multiplayer a player-owned friendly projectile is steered only by
        // its owning client. This prevents server/remote-client target drift.
        if (Projectile.owner == Main.myPlayer)
        {
            // Keep a valid locked target unless another NPC is at least
            // 20% closer. Rapid switching between adjacent enemies would
            // otherwise flood the network with target-change updates.
            NPC nearest = null;
            float bestDistanceSq = 300f * 300f;
            int lockedIndex = (int)Projectile.ai[0] - 1;
            if (lockedIndex >= 0 && lockedIndex < Main.maxNPCs)
            {
                NPC locked = Main.npc[lockedIndex];
                float lockedDistanceSq = Vector2.DistanceSquared(locked.Center, Projectile.Center);
                if (locked.CanBeChasedBy(Projectile) &&
                    lockedDistanceSq < 340f * 340f &&
                    Collision.CanHitLine(Projectile.position, Projectile.width, Projectile.height,
                        locked.position, locked.width, locked.height))
                {
                    nearest = locked;
                    bestDistanceSq = lockedDistanceSq * 0.64f;
                }
            }

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(Projectile))
                    continue;

                float distanceSq = Vector2.DistanceSquared(npc.Center, Projectile.Center);
                if (distanceSq >= bestDistanceSq ||
                    !Collision.CanHitLine(Projectile.position, Projectile.width, Projectile.height,
                        npc.position, npc.width, npc.height))
                    continue;

                bestDistanceSq = distanceSq;
                nearest = npc;
            }

            // ai[0] is serialized by tModLoader: zero means no target,
            // otherwise it holds the target NPC index plus one.
            int nextTarget = nearest == null ? 0 : nearest.whoAmI + 1;
            if (Projectile.ai[0] != nextTarget)
            {
                Projectile.ai[0] = nextTarget;
                Projectile.netUpdate = true;
            }

            if (nearest != null)
            {
                Vector2 desired = (nearest.Center - Projectile.Center)
                    .SafeNormalize(Vector2.UnitY) * 15f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.045f);

                // Homing curves change velocity continuously. Send a bounded
                // update every 12 ticks, plus immediate target-change updates.
                if (++Projectile.localAI[0] >= 12f)
                {
                    Projectile.localAI[0] = 0f;
                    Projectile.netUpdate = true;
                }
            }
            else
                Projectile.localAI[0] = 0f;
        }

        if (!Main.dedServ && Main.rand.NextBool(4))
        {
            int dust = Dust.NewDust(Projectile.position, Projectile.width,
                Projectile.height, DustID.PurpleTorch);
            Main.dust[dust].noGravity = true;
            Main.dust[dust].velocity *= 0.3f;
        }
    }
}
