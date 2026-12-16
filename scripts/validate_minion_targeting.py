#!/usr/bin/env python3
"""Source-level safeguards for shared UMBRA minion targeting.

Static guards only: actual packet flow and NPC tracking require Terraria tests.
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
def read(path: str) -> str:
    return (ROOT / path).read_text(encoding="utf-8")

helper = read("Content/Systems/UMBRAMinionTargeting.cs")
assert "if (projectile.owner == Main.myPlayer)" in helper
assert helper.index("if (projectile.owner == Main.myPlayer)") < helper.index("foreach (NPC candidate in Main.ActiveNPCs)")
assert "owner.HasMinionAttackTargetNPC" in helper
assert "owner.MinionAttackTargetNPC" in helper
assert "marked.CanBeChasedBy(projectile)" in helper
assert "MarkedTargetRange * MarkedTargetRange" in helper
assert "private const int SearchDelayTicks = 10;" in helper
assert "projectile.localAI[0] = SearchDelayTicks;" in helper
assert "projectile.localAI[0]--;" in helper
assert helper.index("if (projectile.localAI[0] > 0f)") < helper.index("foreach (NPC candidate in Main.ActiveNPCs)")
assert "int previousIndex = (int)projectile.ai[0] - 1;" in helper
assert "selected.whoAmI + 1" in helper
assert "projectile.ai[0] = encoded;" in helper
assert "projectile.netUpdate = true;" in helper
assert helper.index("projectile.ai[0] = encoded;") < helper.index("int index = (int)projectile.ai[0] - 1;")
assert "index >= 0 && index < Main.maxNPCs" in helper
assert "target.CanBeChasedBy(projectile)" in helper

names = {
    "VoidMinion": "560f",
    "SovereignMinion": "650f",
    "ColossusEmberMinion": "650f",
    "OverlordInfernoMinion": "700f",
}
for name, radius in names.items():
    source = read(f"Content/Projectiles/{name}.cs")
    assert "using UmbraShatteredNight.Content.Systems;" in source, name
    assert f"UMBRAMinionTargeting.FindTarget(Projectile, owner, {radius})" in source, name
    assert "foreach (NPC " not in source, f"{name} still scans NPCs locally"
    assert "Projectile.owner == Main.myPlayer" in source, f"{name}: owner-only teleport missing"
    assert "Projectile.netUpdate = true;" in source
    assert "Projectile.minion = true;" in source
    assert "Projectile.usesLocalNPCImmunity = true;" in source

print("UMBRA four-minion shared target selection and owner sync: source-level checks passed.")
