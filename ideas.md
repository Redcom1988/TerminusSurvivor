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
| Undying | Tanky beast. Charge tank with Siphon synergy. | Held charges grant armor. Kills grant permanent max health stacks. Siphon is more efficient and hits restore Abyssal Energy. |
| Crush | Crowd control and close AoE. | Big stun slam, pull, launch, shockwaves. |
| Decimation | Long-range AoE and damage over time. | Weaker hits with lower proc that apply vanilla Blight. |
| Seething Rage | Giant fantasy. | Apoptosis 0-100% gives size and stats. Health sacrifice only at 100%. No Overcharge. |

### Base kit changes

- Remove armor per Calamity Charge from the base kit. Charges are Blast ammo only for non-Undying builds.
- Remove lingering spent-charge armor from the base kit (and do not replace it with a new linger).
- Held-charge bonuses end immediately when a charge is spent. No lingering armor or max health from previous held charges.
- The white shield buff only appears when Undying grants charge armor. Regen buff and stack count appear after spending charges.
- Base Terminus keeps 20 base armor, 160/48 health, and 1.0/0.2 regen.
- Reanimate is unchanged for all talents. Apoptosis still builds from kills, and at 100% the next lethal hit triggers Reanimate and resets the bar.

### Undying: armored charge tank with Siphon synergy

Core loop: hold charges for armor. Spend them on Calamity Blast when needed. Rebuild charges with Axe or Siphon. Siphon is more efficient and hits restore Abyssal Energy, so Undying can keep siphoning and holding charges. Kills grow max health permanently.

#### Held charge armor

- Each held Calamity Charge grants armor, example 8 per charge.
- Extra charges from item stock count with diminishing returns using `ChargeBeyondCapFactor = 0.4`.
- Effective charges = `min(held, 4) + max(0, held - 4) * 0.4`.
- Example: 4 held charges = 32 armor. 8 held charges = 44.8 armor.
- Remove move speed and attack speed per charge. Undying is the tank talent, not the speed talent.
- No lingering armor. The moment a charge is consumed, its armor is gone.

#### No life regen from spending charges

- Spending charges does not give life regen or a regen buff.
- Spending only removes held-charge armor immediately. There is no extra penalty debuff.
- Siphon efficiency and Abyssal Energy gain on hits are the tools that help rebuild charges after spending.

#### Health: permanent kill stacks (recommended) vs health per held charge

Option A (recommended): Undying gains permanent max health stacks on kills.

- Normal kill: 1 stack.
- Elite kill: 4 stacks.
- Boss kill: 12 stacks.
- Each stack grants +0.25% of base max health at the current level, so a level 1 Terminus gets +0.4 max health per stack and a level 20 Terminus gets about +2.7 per stack.
- Cap: 200 stacks, or +50% base max health.
- Stacks last for the run. Optional config to reset them each stage instead.
- Stacks show as a separate buff icon, for example a green heart or regen-style icon, with the stack count.
- Example values: 200 normal kills to cap, or a mix with elites and bosses.

Option B: max health per held charge.

- Example: +4% max health per effective held charge. At 4 charges that is +16%, at 8 charges +22.4%.
- Strong while holding, but dropping max health when a charge is spent can clamp current health down. That feels like a punishment for spending, which conflicts with "discourage spending, do not punish it".
- Use only if current health is protected from clamping, for example by keeping health or granting barrier when the max drops.

Why kill stacks are recommended:

- Permanent growth rewards fighting and fits the tank fantasy.
- Spending charges costs armor only, not max health.
- The bonus survives between fights and cannot be lost by pressing Blast.
- The cap stops infinite health scaling in long runs and huge enemy waves.

#### Siphon efficiency

Undying makes Power Siphon more efficient. Start with two changes and test:

1. **Siphon charge gain +50%:** absorbed damage converts into Calamity Charges faster. This is the main way to rebuild held charges at range.
2. **Siphon drain -20%:** drain drops from 20/s to 16/s. More uptime to absorb a full enemy volley.

Optional if Siphon still feels too short:

3. Absorb radius +20% (6m to 7.2m, then scaled by size).
4. Cone half-angle +10 degrees (50 to 60).
5. Lower minimum meter to raise from 20 to 15.

Do not take all of these at once. Charge gain plus drain is enough for the first pass.

#### Hits restore Abyssal Energy

Undying also lets weapon and ability hits refill Abyssal Energy:

- Each unique enemy hit by Massacre Axe restores 1 Abyssal Energy, capped at 4 per swing.
- Each unique enemy hit by Shatterfall (slam or fault line) restores 1 Abyssal Energy, capped at 4 per cast.
- Calamity Blast direct hits keep their normal 8 Abyssal Energy refund.
- Elite and boss hits can count as 2, or stay at 1 for the first test.
- The gain works while Siphon is active, so hitting enemies extends the funnel.
- The gain is still smaller than the drain. It extends Siphon in melee; it does not make Siphon free forever.

This gives Undying a clear Siphon loop:

1. Hold charges for armor.
2. Spend charges on Calamity Blast for burst and healing.
3. Hit enemies with Axe or Shatterfall to refill Abyssal Energy.
4. Raise Siphon, absorb incoming attacks, rebuild charges faster.
5. Get the armor back and keep fighting.

Reanimate stays normal for Undying. No special Apoptosis gain from damage taken or from Siphon unless playtesting shows the revive is too slow.

Suggested tuning fields:

| Field | Example | Purpose |
| --- | --- | --- |
| `UndyingArmorPerCharge` | 8 | Held charge armor |
| `UndyingHealthFractionPerKillStack` | 0.0025 | Max health per kill stack |
| `UndyingEliteKillStacks` | 4 | Stacks for an elite kill |
| `UndyingBossKillStacks` | 12 | Stacks for a boss kill |
| `UndyingHealthStackCap` | 200 | Cap at +50% base max health |
| `UndyingSiphonChargeGainMultiplier` | 1.5 | Siphon charge gain bonus |
| `UndyingSiphonDrainMultiplier` | 0.8 | Siphon drain multiplier |
| `UndyingEnergyPerHit` | 1 | Abyssal Energy per Axe or Shatterfall hit |
| `UndyingEnergyHitCap` | 4 | Cap per swing or cast |
| `UndyingSiphonRadiusMultiplier` | 1.0 | Optional radius bonus |
| `ChargeBeyondCapFactor` | 0.4 | Beyond-cap scaling for held armor |

### Crush: CC and AoE

Crush owns crowd control and close AoE.

- 12m times size slam, no fault line.
- Stun 1.5s, or Weaken 6s on stun-immune enemies.
- Pull inward, launch upward, slow 3s, Grounding.
- Two shockwaves for follow-up AoE damage.
- No damage-taken debuff on Crushed enemies. The cooldown refund stays hidden from the loadout card.
- Reanimate stays.

Open checks: shockwave radius should scale with size, and kill-based cooldown refunds should be counted on the server.

### Decimation: long range and AoE, with vanilla Blight

Decimation should be the long-range area talent. It fires weaker shots with low proc and applies the game's existing Blight debuff.

#### Direct hit changes

- Lower direct hit damage: 2 hits per shot at about 80-90% each instead of 130%.
- Lower proc coefficient: about 0.3 per hit instead of 0.5. Total proc per shot is 0.6 instead of 1.0.
- Keep the 4m splash, but let the splash mainly apply Blight instead of big direct damage.
- Remove or lower the 1.5x charge gain. Try 1.1-1.2x, or 1.0x.

#### Vanilla Blight

RoR2 already has Blight: Acrid's alternate passive. It is `RoR2Content.Buffs.Blight` with `DotController.DotIndex.Blight`. It already has stacking, tick timing, a purple buff icon, and damage attribution. No custom DoT component or new buff is needed.

- Each Decimation blast hit applies Blight on the server with `DotController.InflictDot(victimObject, attackerObject, hitHurtBox, DotController.DotIndex.Blight, duration, damageMultiplier, maxStacksFromAttacker)`.
- Example starting values: 4s duration, 0.5 damage multiplier per hit, max 5 stacks from Terminus.
- Splash applies one Blight stack to each enemy in the 4m radius.
- The two hits of one shot can put two stacks on the same direct target.
- Initial hit proc is 0.3. Blight ticks use vanilla DoT rules and do not proc items.
- Kills from Blight credit Terminus, so they count for Apoptosis and kill effects.
- No spread on death for the first pass. Add it only if the base version feels weak.
- `maxStacksFromAttacker` keeps Terminus's Blight stacks separate from another Blight source, such as an Acrid ally. Check the cap behavior with two Blight sources in a co-op test.

#### Why it works

- Lower burst and lower proc fix the current "strictly better Blast" problem.
- Blight rewards long-range sustained hits and boss damage.
- Splash plus Blight gives a clear area role that differs from Crush.
- Weak against trash that dies in one hit; strong against tanky targets and groups.
- Reanimate stays.

Suggested tuning fields:

| Field | Example | Purpose |
| --- | --- | --- |
| `DecimationBlastDamageCoefficient` | 0.85 | Direct damage per hit |
| `DecimationTracerProcCoefficient` | 0.3 | Proc per hit |
| `DecimationBlastRadius` | 4m | Splash radius |
| `DecimationBlightDuration` | 4s | Blight duration |
| `DecimationBlightDamageMultiplier` | 0.5 | Blight damage per hit |
| `DecimationBlightMaxStacks` | 5 | Max stacks from Terminus |
| `DecimationChargeGainMultiplier` | 1.1 | Charge gain multiplier |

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

1. Undying health: permanent kill stacks (recommended) or max health per held charge? Are the kill stack values and +50% cap right?
2. Undying Siphon: is +50% charge gain and -20% drain enough, or should absorb radius or cone also grow?
3. Abyssal Energy on hit: 1 per Axe or Shatterfall hit with a 4-hit cap, or also extra on Calamity Blast? Should elites and bosses give 2?
4. Is losing held armor on spend with no regen compensation okay, or does spending need another small payoff?
5. Decimation: are 80-90% direct damage, 0.3 proc, 4s Blight, 0.5 multiplier, and 5 max stacks the right starting point?
6. Blight: does `maxStacksFromAttacker` behave well with an Acrid ally using Blight too?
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
