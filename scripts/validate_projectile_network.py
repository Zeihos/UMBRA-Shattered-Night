#!/usr/bin/env python3
"""Projectile ownership, targeting, and minion contact: static regression checks.

Passing this script is not a substitute for a Terraria multiplayer test.
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
def read(path):
    return (ROOT / path).read_text(encoding="utf-8")

orb = read("Content/Projectiles/SovereignArcaneOrb.cs")
owner_guard = "if (Projectile.owner == Main.myPlayer)"
assert owner_guard in orb
assert orb.index(owner_guard) < orb.index("foreach (NPC npc in Main.ActiveNPCs)")
assert orb.index(owner_guard) < orb.index("Projectile.velocity = Vector2.Lerp(")
assert "Collision.CanHitLine(" in orb
assert "npc.CanBeChasedBy(Projectile)" in orb
assert "Projectile.ai[0] = nextTarget;" in orb
assert orb.count("Projectile.netUpdate = true;") >= 2
assert "Projectile.localAI[0] >= 12f" in orb
assert "int lockedIndex = (int)Projectile.ai[0] - 1;" in orb
assert "lockedIndex < Main.maxNPCs" in orb
assert "locked.CanBeChasedBy(Projectile)" in orb
assert "bestDistanceSq = lockedDistanceSq * 0.64f;" in orb
assert orb.index("int lockedIndex") < orb.index("foreach (NPC npc in Main.ActiveNPCs)")
assert "Projectile.usesLocalNPCImmunity = true;" in orb
assert "Projectile.localNPCHitCooldown = 20;" in orb
assert "Projectile.hostile = false;" in orb

void = read("Content/Projectiles/VoidMinion.cs")
for needle in (
    "Projectile.minion = true;",
    "Projectile.usesLocalNPCImmunity = true;",
    "Projectile.localNPCHitCooldown = 22;",
    "owner.HasMinionAttackTargetNPC",
    "owner.MinionAttackTargetNPC < Main.maxNPCs",
    "designated.CanBeChasedBy(Projectile)",
    "owner.HasBuff(ModContent.BuffType<VoidMinionBuff>())",
    "Projectile.timeLeft = 2;",
    "Projectile.owner == Main.myPlayer &&",
    "Projectile.netUpdate = true;",
):
    assert needle in void, f"VoidMinion regression: {needle}"

for name in ("SovereignMinion", "ColossusEmberMinion", "OverlordInfernoMinion"):
    code = read(f"Content/Projectiles/{name}.cs")
    assert "Projectile.owner == Main.myPlayer" in code, f"{name}: remote teleport"
    assert "Projectile.Center = owner.Center;" in code
    assert "Projectile.netUpdate = true;" in code

# Verify boss attacks still use *hostile* projectiles and player weapons use
# friendly ones, so network changes don't change who takes damage.
for name in ("UmbralBolt", "AstralPulse", "ColossusCinder"):
    code = read(f"Content/Projectiles/{name}.cs")
    assert "Projectile.hostile = true" in code, f"{name}: must damage players"
    assert "Projectile.friendly = false" in code, f"{name}: must not damage enemies"
for name in ("SovereignArcaneOrb", "VoidMinion"):
    code = read(f"Content/Projectiles/{name}.cs")
    assert "Projectile.friendly = true" in code, f"{name}: must damage enemies"
    assert "Projectile.hostile = false" in code, f"{name}: must not damage players"

print("UMBRA projectile owner authority, homing sync, minion recovery and hit flags: static checks passed.")
