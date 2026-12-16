using Microsoft.Xna.Framework;
using Terraria;

namespace UmbraShatteredNight.Content.Systems;

/// <summary>
/// Shared, owner-authoritative target selection for UMBRA contact minions.
/// ai[0] encodes NPC index + 1 (0 means no target), so a non-owner client
/// follows the synced target instead of choosing a different NPC locally.
/// </summary>
internal static class UMBRAMinionTargeting
{
    private const float MarkedTargetRange = 1000f;
    private const int SearchDelayTicks = 10;

    internal static NPC FindTarget(Projectile projectile, Player owner, float detectionRange)
    {
        if (projectile.owner == Main.myPlayer)
        {
            NPC selected = null;

            // Player-designated targets always take priority over auto-targets.
            if (owner.HasMinionAttackTargetNPC)
            {
                int markedIndex = owner.MinionAttackTargetNPC;
                if (markedIndex >= 0 && markedIndex < Main.maxNPCs)
                {
                    NPC marked = Main.npc[markedIndex];
                    if (marked.CanBeChasedBy(projectile) &&
                        Vector2.DistanceSquared(owner.Center, marked.Center) <
                        MarkedTargetRange * MarkedTargetRange)
                        selected = marked;
                }
            }

            if (selected == null)
            {
                int previousIndex = (int)projectile.ai[0] - 1;
                if (previousIndex >= 0 && previousIndex < Main.maxNPCs)
                {
                    NPC previous = Main.npc[previousIndex];
                    if (previous.CanBeChasedBy(projectile) &&
                        Vector2.DistanceSquared(projectile.Center, previous.Center) <
                        detectionRange * detectionRange)
                        selected = previous;
                }

                // No valid lock: scan at most every ten ticks rather than
                // scanning all NPCs on every frame on every client.
                if (selected == null)
                {
                    if (projectile.localAI[0] > 0f)
                        projectile.localAI[0]--;
                    else
                    {
                        projectile.localAI[0] = SearchDelayTicks;
                        float nearestDistanceSq = detectionRange * detectionRange;
                        foreach (NPC candidate in Main.ActiveNPCs)
                        {
                            if (!candidate.CanBeChasedBy(projectile))
                                continue;

                            float distanceSq = Vector2.DistanceSquared(
                                projectile.Center, candidate.Center);
                            if (distanceSq < nearestDistanceSq)
                            {
                                selected = candidate;
                                nearestDistanceSq = distanceSq;
                            }
                        }
                    }
                }
                else
                    projectile.localAI[0] = 0f;
            }

            int encoded = selected == null ? 0 : selected.whoAmI + 1;
            if (projectile.ai[0] != encoded)
            {
                projectile.ai[0] = encoded;
                projectile.netUpdate = true;
            }
        }

        int index = (int)projectile.ai[0] - 1;
        if (index >= 0 && index < Main.maxNPCs)
        {
            NPC target = Main.npc[index];
            if (target.CanBeChasedBy(projectile))
                return target;
        }
        return null;
    }
}
