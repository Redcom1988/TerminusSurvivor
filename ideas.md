# Terminus ideas

Design notes for future work. Nothing here is implemented unless a section says so.

---

## Seething Rage and Reanimate

### The conflict

Seething Rage and Reanimate currently pull in opposite directions.

- Seething Rage wants high Apoptosis for size, armor, damage, and Overcharge.
- Reanimate consumes Apoptosis at lethal damage, then resets it to 0.
- A Seething Rage player can lose their whole stat build on the revive.

Removing Reanimate from Seething Rage is a reasonable direction. Replacing it with another mechanic is better than only deleting it, unless Seething Rage is meant to be the pure high-risk talent.

---

### Option 1: Seething Rage simply disables Reanimate

- Seething Rage gets no revive. Apoptosis never resets from a revive.
- Simple and clear. No new state machine work.
- Pure nerf unless Seething Rage gets a small compensation.
- Good as a config option or fallback.

---

### Option 2: Seething Rage turns Reanimate into "Dying Stand"

On lethal damage, Terminus does not collapse. He enters a half-dead state for a fixed time.

Example values:

| Setting | Value |
| --- | --- |
| Duration | 5 seconds |
| Damage taken | reduced by 75% to 90%, not zero |
| Health drain | 8% max health per second, or 10%/s at higher Overcharge |
| Healing | Axe, Calamity Blast, and Shatterfall healing still works at full value |
| Survive | timer ends while alive: leave the state at 20% to 25% health |
| Fail | health reaches 0 during the state: die normally |
| Actions | can still attack, move, and gain Apoptosis during the state |
| UI | clear HUD ring and sound show the timer |

Why it fits Seething Rage:

- Turns the healing kit into a real survival tool.
- Keeps Apoptosis active instead of consuming it.
- Higher Overcharge can make it riskier or more rewarding.
- Has counterplay: keep hitting to heal through the drain.

Costs:

- Highest implementation effort of these options.
- Needs networked state and timer, HUD display, VFX/SFX.
- Needs clear rules for stun, DoT, ally healing, and death during the state.
- Needs tuning so healing through the drain is possible but not trivial.

This is a strong fit for Seething Rage.

---

### Option 3: Undying talent gets "Undying Will"

On lethal damage, Terminus ignores death for a short time and gains bonuses.

Example values:

- Duration: 4 seconds.
- Invulnerable, or takes heavily reduced damage.
- Gains damage, attack speed, and move speed.
- When the timer ends, he dies.
- Kills during the window could extend it, or grant a real revive at low health.

Why it fits the name: "Undying" sounds like refusing to die.

Problems:

- If it always kills him when the timer ends, it can feel like "you only die later."
- If a boss or enemy kill during the window saves him, it becomes another revive.
- Undying already gives armor and speed per charge. Adding a second life makes Undying the full survival talent and may make it too safe.
- Base Reanimate still exists, so Undying would have two death-cheat mechanics. Pick one rule: Undying Will replaces Reanimate, or only one can trigger per stage.

Good fit if Undying becomes "survive and refuse death" and Seething Rage becomes pure offense/scaling.

---

### Option 4: Seething Rage turns Reanimate into a finishing eruption

A middle ground that keeps the current flow:

- Lethal damage still triggers Reanimate.
- Instead of reviving at 50% health, he erupts and dies.
- Or he revives with much lower health and no invulnerability.
- Or he keeps Reanimate, but Overcharge is not lost on revive.

Smallest change to the current code. Keeps the "undead juggernaut" feel. Does not solve the Apoptosis reset conflict unless the bar reset also changes.

---

### Option 5 (archived): Second Wind (Borderlands 2 style)

On lethal damage, Terminus does not collapse or erupt. He refuses to fall and gets one short window to earn his life back by killing an enemy.

This is the Borderlands 2 "Fight For Your Life" loop adapted to RoR2.

#### Core loop

| Step | Rule |
| --- | --- |
| Trigger | Lethal damage while Apoptosis is full. Consume 100 Apoptosis. |
| Window | 8 seconds. |
| Health | Locked at 1 HP. Incoming lethal damage is consumed during the window. The timer is the real health bar. |
| Movement | 25% slower. |
| Actions | Axe, Calamity Blast, Shatterfall, and Siphon still work. |
| Healing | Does not end the state. The bar is locked until the window ends. |
| Win | Terminus kills an enemy before the timer ends. |
| Win reward | Exit the state, heal to 25% max health, gain 1s invulnerability, and restore 25 Apoptosis. |
| Fail | Timer reaches 0. Terminus dies normally. |
| Reanimate | Disabled for Seething Rage while Second Wind is active. No collapse, no eruption. |

Killing any enemy counts: normal, elite, or boss. The final boss dying during the window counts before the run ends.

#### Why it fits

- It is the BL2 fantasy: you are almost dead, so you go all-in for one kill.
- It rewards aggression, which is exactly what Seething Rage is about.
- It does not give a free revive. You must earn it.
- It keeps Apoptosis as a real resource instead of deleting it for an auto-revive.
- Axe, Blast, and Shatterfall healing still matter after the revive, because you come back at low health.

#### Open questions

- Should Second Wind require full Apoptosis, or trigger on any lethal hit with a once-per-stage cooldown?
  - Full Apoptosis keeps the resource loop and prevents early free saves. This is the safer first version.
  - Any lethal hit is closer to BL2, but much stronger. Add a stage cooldown or a config gate.
- Should an ally kill count, or only Terminus's own kill?
  - Own kill gives clear ownership and matches BL2.
  - Any team kill is friendlier in co-op. Make this a config option.
- What happens if no enemy is alive or reachable when it triggers?
  - Then the run ends unless the stage/boss dies in time. That is the intended risk.
- What about damage over time from an item? It counts if the kill is credited to Terminus.
- What if a teammate revives Terminus with an item during the window? End Second Wind cleanly and keep the revive.
- Can he still use Siphon to absorb damage?
  - Yes, but it does not refill the timer. The timer only stops on a kill or timeout.

#### UI and feedback

- A clear countdown bar or ring on the HUD.
- Red or ghostly aura while active.
- Start, success, and fail sounds.
- Short "Second Wind" banner on success.
- Screen desaturation or red vignette is optional. RoR2 does not make that easy, so an aura plus HUD timer is enough for the first pass.
- No new animation is required for the first pass. Use a hunched or slowed movement pose, or keep the current locomotion at 25% slower speed.

#### Tuning fields

| Field | Default | Purpose |
| --- | --- | --- |
| `SecondWindDuration` | 8s | Time to get a kill |
| `SecondWindMoveSpeedPenalty` | -0.25 | Slower movement while down |
| `SecondWindReviveHealthFraction` | 0.25 | Health after success |
| `SecondWindReviveApoptosis` | 25 | Apoptosis after success |
| `SecondWindInvulnerability` | 1s | Safe moment after success |
| `SecondWindRequiredApoptosis` | 100 | Cost and trigger threshold |
| `SecondWindAllowAllyKills` | false | Co-op kill credit |

#### Implementation notes

- `TerminusApoptosis.TryInterceptLethal` is the entry point. When Seething Rage is active and Apoptosis is full, start Second Wind instead of Reanimate.
- While active, intercept lethal damage and keep health at 1, or set health to 1 and consume all lethal hits.
- Tick the timer on the server in `FixedUpdate`.
- `TerminusHooks.OnCharacterDeath` already runs on the server with `DamageReport`. Check whether the attacker is Terminus and Second Wind is active. If yes, call `CompleteSecondWind`.
- On success, heal to the configured fraction, clear the state, and start the invulnerability timer.
- On timeout, clear the state first, then kill Terminus normally so the death hook cannot re-enter Second Wind.
- Send start, success, and fail events to clients. Reuse `NetVfxSpawn` with new event kinds, like Reanimate.
- Clients mirror the local timer for HUD only. The server decides success or failure.

#### Pros and cons

Pros:

- Strong Borderlands 2 feel.
- Active and skill-based.
- Fits Seething Rage's aggressive identity.
- More interesting than simply deleting Reanimate.

Cons:

- Needs a server timer, client events, HUD, and clean kill/death hooks.
- A boss with no adds can be an automatic fail unless the boss itself dies in the window.
- Strong in dense enemy waves, weak against single bosses. Tune duration and Apoptosis cost after playtests.

---

### Option 6 (archived): Undying turns Reanimate into "Last Stand"

On lethal damage, Undying does not die and does not revive. Terminus drops to 25% health and enters a short Last Stand. His health drains rapidly, damage taken is heavily reduced, and he must heal through the drain with his own ability healing. Item and proc healing is turned off during the state.

This gives Undying the "refuse to fall" identity and makes the healing kit the way out.

#### How it connects to Apoptosis

Apoptosis should be the charge meter for Last Stand, just as it is for Reanimate.

- Last Stand is ready when Apoptosis is full (100%).
- Lethal damage at full Apoptosis consumes the bar and starts Last Stand.
- During Last Stand, Apoptosis stays at 0 and cannot be gained.
- On success, restore 25 Apoptosis so the bar is not empty after the state.
- On failure, Terminus dies normally. The bar is already spent, so Last Stand cannot trigger again.

Without extra gain sources, Undying fills Apoptosis slowly because only kills give it. Give Undying its own way to charge the bar so Apoptosis fits the charge-tank identity:

- Kills give the normal Apoptosis.
- Each Calamity Charge spent gives a small amount of Apoptosis, for example 3.
- Taking enemy damage gives a small amount of Apoptosis, for example 1 per 10% max health lost.
- The global `ApoptosisGainMultiplier` and level falloff still apply.

This makes the loop: hold charges, spend charges with Blast, take hits, fill Apoptosis, and earn Last Stand.

#### Example values

| Setting | Example | Purpose |
| --- | --- | --- |
| Trigger | Lethal damage at 100% Apoptosis | Same readiness rule as Reanimate |
| Starting health | 25% max health | Always starts low, never a full reset |
| Duration | 5s | Short window to outheal the drain |
| Health drain | 8% max health per second, true damage | 40% max health over a full state; bypasses armor and damage reduction |
| Enemy damage taken | 15% of normal (85% reduction) | Massive DR, but enemy hits still matter |
| Item and proc healing | 0% | Leeching Seed, Harvesters Scythe, regen, and similar healing are off |
| Ability healing | 100% | Axe, Calamity Blast, and Shatterfall heals still work |
| Ally healing | 50% or 0%, config choice | Co-op balance knob |
| On success | Leave state at current health, 1.5s invulnerability, restore 25 Apoptosis | Survive and keep playing |
| On failure | Health reaches 0 during the state | Die normally |

How hard is the heal check with these numbers?

- Start at 25% health.
- Drain is 40% max health over 5 seconds.
- To finish at 25% health, heal 40% max health in 5 seconds, or 8% per second.
- Axe can reach 6-10% per swing against a pack, and Shatterfall 8% per cast.
- Single target is much harder. That is intended: Last Stand is a crowd-fight survival tool, not a free boss-fight pass.

Tune drain first, then duration. Higher drain pushes players toward packs and Blast volleys. Lower drain makes single-target survivable.

#### What else Last Stand can do

- **Movement:** 20% slower while active. Keeps the "heavy dying giant" feel.
- **Charges:** Undying still keeps its armor per charge. Its move and attack speed should be reduced from current values so Last Stand is the main attraction.
- **Apoptosis readout:** flash the Apoptosis bar or show a white shield icon when Last Stand is ready.
- **State UI:** a countdown bar plus a red or gold aura. Reuse the Rage aura material if a new effect is not ready.
- **Sound:** heartbeat loop or armor-crack sound while active; a clear success and failure cue.
- **Damage tuning:** if 8%/s is too hard, try 6%/s for 5s (30% total). If too easy, try 10%/s for 5s (50% total).

#### Interaction rules

- Reanimate is disabled while Undying is active. Last Stand replaces it.
- Seething Rage is a different talent. Undying does not get Second Wind.
- Any lethal hit during Last Stand is not intercepted again. The state is already the second chance.
- Base health regeneration is off during Last Stand. It counts as passive healing, not ability healing.
- Barrier and shield: enemy damage hits barrier first, but the health drain goes straight to health. Or disable barrier gain during Last Stand for a cleaner heal check. Pick one and test it.
- Stun and movement locks still apply. A stun during low health is dangerous.
- On success, clear the drain and return to normal stats immediately.

#### Why this fits Undying

- The name "Undying" now means refusing to fall, not a free revive.
- It turns the Axe, Blast, and Shatterfall healing into active survival tools.
- Apoptosis stays meaningful instead of being a Reanimate-only bar.
- Charges now have a second purpose: spend them to fuel Apoptosis.

#### Implementation notes

- `TerminusApoptosis.TryInterceptLethal` is the single entry point. Add a `TerminusTalent.Talent.Undying` branch before Reanimate.
- Server tracks `lastStandActive`, `lastStandTimer`, and drain tick in `FixedUpdate`.
- On trigger: set health to 25% of max, consume Apoptosis, start timer, send a start event to clients through `NetVfxSpawn`.
- Enemy damage reduction can be applied in `TerminusHooks.OnTakeDamage` by multiplying `damageInfo.damage` while Last Stand is active. The drain bypasses this by using a separate true-damage path, or by changing health directly on the server.
- Block item and proc healing by hooking `HealthComponent.Heal`. Use a static flag around the mod's own ability heal calls so Axe, Blast, and Shatterfall still heal during Last Stand. Do not block the Reanimate heal; Reanimate is disabled for Undying anyway.
- On success: clear the state, grant invulnerability, restore Apoptosis, send an end event.
- On failure: clear the state first, then kill Terminus normally so the lethal hook cannot re-enter Last Stand.
- Clients mirror the timer and aura for display only. The server owns health, drain, healing, and success/failure.
- Extra Apoptosis tuning fields: `LastStandApoptosisPerChargeSpent`, `LastStandApoptosisPerTenPercentHealthLost` (or `...PerDamageFraction`).

---

## Current talent direction (latest)

This is the current plan. Earlier sections on Second Wind, Last Stand, Dying Stand, and Undying Will are archived ideas, not current plans.

All four talents use the same Reanimate passive. No talent replaces or disables Reanimate.

| Talent | Fantasy | Core mechanic |
| --- | --- | --- |
| Undying | Tanky beast. Charge tank with Siphon synergy. | Held charges grant armor and max health. Spending charges grants temporary life regen. |
| Crush | Crowd control and close AoE. | Big stun slam, pull, launch, shockwaves. |
| Decimation | Long-range AoE and damage over time. | Weaker hits with lower proc that apply a Blight-like stacking DoT. |
| Seething Rage | Giant fantasy. | Apoptosis 0-100% gives size and stats. Health sacrifice only at 100%. No Overcharge. |

### Base kit changes

- Remove armor per Calamity Charge from the base kit. Charges are Blast ammo only for non-Undying builds.
- Remove lingering spent-charge armor from the base kit (and do not replace it with a new linger).
- Held-charge bonuses end immediately when a charge is spent. No lingering armor or max health from previous held charges.
- The white shield buff only appears when Undying grants charge armor. Regen buff and stack count appear after spending charges.
- Base Terminus keeps 20 base armor, 160/48 health, and 1.0/0.2 regen.
- Reanimate is unchanged for all talents. Apoptosis still builds from kills, and at 100% the next lethal hit triggers Reanimate and resets the bar.

### Undying: armored charge tank with Siphon synergy

Core loop: hold charges for armor and max health. Spend charges on Calamity Blast when needed, get a short life regen window to recover, then refill charges with the Axe or Siphon.

#### Held charge bonuses

Each held Calamity Charge grants:

- Armor, example 8 per charge.
- Max health, example 4% per charge.

Extra charges from item stock count with diminishing returns using the existing `ChargeBeyondCapFactor = 0.4`.

Effective charges = `min(held, 4) + max(0, held - 4) * 0.4`.

Example totals:

| Held charges | Effective charges | Armor at 8 each | Max health at 4% each |
| --- | --- | --- | --- |
| 4 | 4.0 | 32 | +16% |
| 6 | 4.8 | 38.4 | +19.2% |
| 8 | 5.6 | 44.8 | +22.4% |

These replace the old move speed and attack speed per charge.

- Remove `MoveSpeedPerCharge` and `AttackSpeedPerCharge` from Undying. It is the tank talent, not the speed talent.
- Keep only armor and max health as held-charge bonuses.
- No lingering armor or max health after spending. The moment a charge is consumed, the held bonus drops.

#### Spending charges gives life regen

Spending charges should be discouraged by the loss of armor and max health, but not punished further.

- Each charge spent grants a temporary life regen stack, for example 1.5% max health per second per stack.
- Duration, example 4 seconds. Each new spend refreshes the duration.
- Effective charges spent use the same beyond-cap scaling: `min(spent, 4) + max(0, spent - 4) * 0.4`.
- Example: spending 4 charges at once gives 6% max health per second for 4s. In return, Terminus loses 32 armor and 16% max health until charges are rebuilt.
- No instant heal. The regen is over time, so it rewards staying alive and continuing to fight.
- Cap total regen stacks at the current effective max charges, for example 5.6 stacks with 8 max charges.
- Name idea: "Undying Vigor". Green regen icon or vanilla regen-style icon with a stack count.

Why this fits "discourage, do not punish":

- Holding charges is clearly better for raw tankiness.
- Spending is not a trap. It gives a soft recovery window instead of a penalty debuff.
- Blast remains a real decision: spend to burst or heal now, and lose armor and max health while the regen runs.

#### Siphon synergy

Yes, Undying should reward Siphon. It gives Undying a second way to refill held charges without only swinging the Axe.

Options to test, from simplest to deepest:

1. **Siphon charge gain bonus:** Undying increases Siphon charge gain by 25-50%. This makes Siphon the fast way to rebuild held charges in ranged fights.
2. **Absorbed damage grants Vigor:** absorbing enemy attacks grants Undying Vigor stacks. Example: each 10% of level health absorbed grants 1 stack of life regen for 4s, capped at 4-5 stacks.
3. **Siphon efficiency:** Undying reduces Siphon drain by 15-20%, or slightly increases the absorb cone. This is more sustain while channeling.

Recommended first test: option 1 plus a small version of option 2. Keep option 3 if Siphon still feels too short.

This creates the loop: spend charges on Blast, get regen, raise Siphon to absorb the counterattack, refill charges, and get armor and max health back.

Reanimate stays normal for Undying. No special Apoptosis gain from damage taken or from Siphon unless playtesting shows the revive is too slow.

Suggested tuning fields:

| Field | Example | Purpose |
| --- | --- | --- |
| `UndyingArmorPerCharge` | 8 | Held charge armor |
| `UndyingHealthFractionPerCharge` | 0.04 | Held charge max health |
| `UndyingRegenFractionPerSecondPerChargeSpent` | 0.015 | Vigor regen per effective charge spent |
| `UndyingRegenDuration` | 4s | Vigor duration |
| `UndyingSiphonChargeGainMultiplier` | 1.5 | Siphon charge gain bonus |
| `UndyingSiphonVigorPerHealthFraction` | optional | Vigor from absorbed damage |
| `ChargeBeyondCapFactor` | 0.4 | Beyond-cap scaling for armor, health, and spent-charge regen |

### Crush: CC and AoE

Crush owns crowd control and close AoE.

- 12m times size slam, no fault line.
- Stun 1.5s, or Weaken 6s on stun-immune enemies.
- Pull inward, launch upward, slow 3s, Grounding.
- Two shockwaves for follow-up AoE damage.
- No damage-taken debuff on Crushed enemies. The cooldown refund stays hidden from the loadout card.
- Reanimate stays.

Open checks: shockwave radius should scale with size, and kill-based cooldown refunds should be counted on the server.

### Decimation: long range and AoE, with a Blight-like DoT

Direct hit changes:

- Lower direct hit damage: 2 hits per shot at about 80-90% each instead of 130%.
- Lower proc coefficient: about 0.3 per hit instead of 0.5. Total proc per shot is 0.6 instead of 1.0.
- Keep the 4m splash, but the splash should mainly apply the DoT, not big direct damage.
- Remove or lower the 1.5x charge gain. Try 1.1-1.2x, or 1.0x.

Blight-like debuff idea, name TBD: "Decimation" or "Blight".

- Each Decimation hit applies one stack to the target and refreshes its duration.
- Example: 1 stack per hit, 4s duration, max 5 stacks.
- Each stack ticks for a share of damage stat, for example 12-15% per second, every 0.5s.
- Splash applies one stack to each enemy in the 4m radius.
- The two hits of one shot can put two stacks on the same direct target.
- DoT ticks do not proc items. Only the initial hit uses the lower proc coefficient.
- DoT is attributed to Terminus so kills and Apoptosis credit him.
- Optional: when a Blighted enemy dies, pass 1 stack to the nearest enemy in a small radius. Test only if the base version feels weak.

Why it works:

- Lower burst and lower proc fix the current "strictly better Blast" problem.
- DoT rewards long-range sustained hits and boss damage.
- Splash plus DoT gives a clear area role that differs from Crush.
- Weak against trash that dies in one hit; strong against tanky targets and groups.
- Reanimate stays.

Implementation idea: a server-side `TerminusBlight` component on the victim plus a visible `BuffDef` for stack count. Tick every 0.5s on the server. If a custom DoT is too much work, vanilla Bleed is the fallback, but a custom buff gives the stack display and exact control.

### Seething Rage: giant fantasy, no Overcharge, same Reanimate

Remove the 100-150% Overcharge bar and its decay. Seething Rage uses the same Reanimate as every other talent.

What stays:

- Apoptosis from 0-100% gives size, armor, damage, move speed, and attack speed changes per percent.
- At 100% Apoptosis, Terminus is at full giant size and full stat bonuses.
- Kills and hits with Seething Rage build Apoptosis.
- Reanimate at 100% Apoptosis. It consumes the bar and resets Terminus to small after the revive. That reset is an accepted tradeoff for the giant build.

What changes:

- No Overcharge state above 100%. No Overcharge decay timer.
- Health sacrifice (Rage) only happens at 100% Apoptosis.
- Below 100% Apoptosis: no health sacrifice, no Rage bonus.
- At 100% Apoptosis: abilities pay fixed true self-damage and grant Rage bonus damage for 2s.
- The sacrifice ignores armor and damage reduction and cannot kill Terminus.
- Health sacrifice at 100% does not reduce Apoptosis. You stay at 100% and keep paying health for Rage until the bar is consumed by Reanimate.

Example fixed Rage costs at 100% Apoptosis:

| Ability | Health cost | Rage bonus at 12% damage per 1% paid |
| --- | --- | --- |
| Primary | 5% | +60% for 2s |
| Secondary | 3% | +36% for 2s |
| Utility | 6% | +72% for 2s |

Costs stack into a cap, for example +200%. Tune the fixed costs after testing. The old 100-150% scaling costs and `Rage Costs` keyword go away.

Keyword cleanup:

- Delete Overcharge keyword and its related config fields.
- Rage keyword: "At 100% Apoptosis, abilities sacrifice health to deal extra damage for 2s. The sacrifice ignores armor and damage reduction and cannot kill you."
- Seething keyword: per-percent stat and size changes only.

Balance watch:

- Area scaling from size is the strongest part. Consider a softer radius scale separate from model size, as noted in `docs/balance-checks.md`.
- Without Overcharge, Seething Rage loses a damage knob. Tune per-percent damage and fixed Rage costs instead.

### Open questions

1. Undying armor and max health per held charge: are 8 armor and 4% max health right, or should one be lower?
2. Undying Vigor: 1.5% max health per second per effective charge spent for 4s, or a flat hp/s value?
3. Should Undying cap held-charge bonuses at the base 4 charges only, or keep the 0.4 beyond-cap scaling for item stock?
4. Siphon synergy: charge gain bonus only, absorbed-damage Vigor only, or both? Should Siphon drain also be reduced?
5. Decimation Blight: max stacks, tick rate, and whether it spreads on death.
6. Should the Decimation DoT use a custom buff ticker or vanilla Bleed?
7. Seething Rage fixed Rage costs at 100% Apoptosis: 5/3/6% or another spread?
8. Is losing the giant form on Reanimate acceptable, or should Seething Rage keep 25-50 Apoptosis after revive? (Current plan: same Reanimate, bar resets to 0.)

---

## Archived death-mechanic wiring (not current)

All talents now use Reanimate, so this is reference only.

Right now `TerminusApoptosis.TryInterceptLethal` and `FixedUpdate` hold the whole Reanimate sequence. Split death behavior into a separate strategy later.

| Mode | Owner | Behavior |
| --- | --- | --- |
| 0 | Default | Current Reanimate |
| 1 | Seething Rage | Disable Reanimate. No special death state. |
| 2 | Seething Rage option | Dying Stand |
| 3 | Undying option | Undying Will |
| 4 | Seething Rage default | Second Wind |
| 5 | Undying default | Last Stand |

Suggested config shape:

- `[Gameplay] SeethingRageDeathMode` as an int or enum.
- Tuning fields for each mode: duration, drain per second, damage reduction, exit health, Undying Will bonuses.
- The active talent picks the default mode. The config can override it for testing.
- Add a client visual event through `NetVfxSpawn` for the new state, as Reanimate already does.
- Keep one death interceptor so Reanimate, Dying Stand, and Undying Will cannot both trigger on the same lethal hit.

Not current: all talents use Reanimate. Revisit only if a talent later gets its own death mechanic.
