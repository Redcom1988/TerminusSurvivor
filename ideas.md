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

### Option 5: Second Wind (Borderlands 2 style) — preferred for Seething Rage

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

### Option 6: Undying turns Reanimate into "Last Stand"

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

### Current recommendation

- **Undying:** replace Reanimate with **Last Stand**. Keep charge armor, cut the free move and attack speed, and use charges plus damage taken to build Apoptosis.
- **Seething Rage:** replace Reanimate with **Second Wind**. Keep Dying Stand as an alternate mode if kill-based survival is too frustrating.
- **Crush and Decimation:** keep Reanimate as the base passive.
- One death mechanic per build. Do not stack Reanimate with Last Stand or Second Wind.

---

## Talent identity rework (new direction)

This section supersedes the earlier recommendations where they conflict.

Goal: each talent owns one clear fantasy.

| Talent | Fantasy | Death mechanic |
| --- | --- | --- |
| Undying | Tanky beast. Hold charges, take hits, refuse to die. | Last Stand |
| Crush | Crowd control and close AoE. | Reanimate |
| Decimation | Long-range AoE and damage over time. | Reanimate |
| Seething Rage | Giant fantasy. Size and stats from Apoptosis. | Second Wind |

### Base kit changes

- Remove armor per Calamity Charge from the base kit. Charges are Blast ammo only for non-Undying builds.
- Remove lingering spent-charge armor from the base kit. It was added for the old charge-armor design.
- The white shield buff only appears when Undying grants charge armor.
- Base Terminus keeps 20 base armor, 160/48 health, and 1.0/0.2 regen.
- Reanimate stays as the base passive for Crush and Decimation.
- Undying replaces Reanimate with Last Stand. Seething Rage replaces Reanimate with Second Wind.

### Undying: tanky beast

Core loop: hold charges for defense, get hit to build Apoptosis, use Last Stand when it is full.

- Each held Calamity Charge grants armor. Example: 8 armor per held charge.
- Armor only counts the first 4 held charges. Extra charges from item stock are still Blast ammo, but do not add armor. This stops Backup Magazine from giving 60-70 armor.
- Spending a charge on Blast removes that armor immediately. No lingering armor by default, or a short 4s linger only for Undying if it feels too harsh. Test both.
- Remove move speed and attack speed per charge. Undying is not the speed talent. If it feels too slow, give +2% move speed per held charge at most.
- Full-charge bonus idea: while at 4+ held charges, gain a small bonus such as +10% max health or a slow barrier trickle. Pick one, not both.

How Undying builds Apoptosis:

- Kills give normal Apoptosis.
- Taking enemy damage gives Apoptosis. Example: 1 Apoptosis per 5% max health lost, or 2 per 10%.
- Spending charges does not give Apoptosis. The talent should reward holding charges, not dumping them.
- During Last Stand, Apoptosis stays at 0 and cannot be gained.
- On Last Stand success, restore 25 Apoptosis.

Last Stand from the earlier section still applies:

- Lethal hit at 100% Apoptosis starts Last Stand, consumes the bar, and sets health to 25%.
- Lasts about 5 seconds.
- Drain about 8% max health per second as true damage.
- Enemy damage taken is heavily reduced, about 85%.
- Item, proc, and regen healing are disabled.
- Own ability heals (Axe, Blast, Shatterfall) still work. Spending charges to heal with Blast costs armor during the state, so it is a real choice.
- Survive the timer: exit at current health, 1.5s invulnerability, restore 25 Apoptosis.
- Fail: die normally.

Why it works:

- Holding charges gives armor and survival.
- Taking hits charges Last Stand.
- Spending charges is a real defensive loss.
- Blast is still a panic button for healing or burst, but it costs tankiness.

### Crush: CC and AoE

Crush already owns this space.

- 12m times size slam, no fault line.
- Stun 1.5s, or Weaken 6s on stun-immune enemies.
- Pull inward, launch upward, slow 3s, Grounding.
- Two shockwaves for follow-up AoE damage.
- No damage-taken debuff on Crushed enemies. The cooldown refund stays hidden from the loadout card.
- Keep Reanimate.

Open checks: shockwave radius should scale with size, and kill-based cooldown refunds should be counted on the server.

### Decimation: long range and AoE, with a Blight-like DoT

Current Decimation is mostly a direct damage upgrade. Change it into a long-range attrition and area talent.

Direct hit changes:

- Lower direct hit damage: 2 hits per shot at about 80-90% each instead of 130%.
- Lower proc coefficient: about 0.3 per hit instead of 0.5. Total proc per shot is 0.6 instead of 1.0.
- Keep the 4m splash, but the splash should mainly apply the DoT, not big direct damage.
- Remove or lower the 1.5x charge gain. Try 1.1-1.2x, or 1.0x.

Blight-like debuff idea, name TBD: "Decimation" or "Blight":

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
- Splash + DoT gives a clear area role that differs from Crush.
- Weak against trash that dies in one hit; strong against tanky targets and groups.

Implementation idea: a server-side `TerminusBlight` component on the victim plus a visible `BuffDef` for stack count. Tick every 0.5s on the server. If a custom DoT is too much work, vanilla Bleed is the fallback, but a custom buff gives the stack display and exact control.

### Seething Rage: giant fantasy, no Overcharge

Remove the 100-150% Overcharge bar and its decay.

What stays:

- Apoptosis from 0-100% gives size, armor, damage, move speed, and attack speed changes per percent.
- At 100% Apoptosis, Terminus is at full giant size and full stat bonuses.
- Kills and hits with Seething Rage build Apoptosis.
- Reanimate is replaced by Second Wind.

What changes:

- No Overcharge state above 100%. No Overcharge decay timer.
- Health sacrifice (Rage) only happens at 100% Apoptosis.
- Below 100% Apoptosis: no health sacrifice, no Rage bonus.
- At 100% Apoptosis: abilities pay fixed true self-damage and grant Rage bonus damage for 2s.
- The sacrifice ignores armor and damage reduction and cannot kill Terminus.
- Health sacrifice at 100% does not reduce Apoptosis. You stay at 100% and keep paying health for Rage until you spend the bar on Second Wind or lose it another way.

Example fixed Rage costs at 100% Apoptosis:

| Ability | Health cost | Rage bonus at 12% damage per 1% paid |
| --- | --- | --- |
| Primary | 5% | +60% for 2s |
| Secondary | 3% | +36% for 2s |
| Utility | 6% | +72% for 2s |

Costs stack into a cap, for example +200%. Tune the fixed costs after testing. The old 100-150% scaling costs and `Rage Costs` keyword go away.

Keyword cleanup:

- Delete Overcharge keyword and its related config fields.
- Rage keyword: "At 100% Apoptosis, abilities sacrifice health to deal extra damage for 2s. Higher health cost gives more damage. The sacrifice ignores armor and damage reduction and cannot kill you."
- Seething keyword: per-percent stat and size changes only.

Second Wind connection:

- Second Wind triggers on lethal damage at 100% Apoptosis and consumes the bar.
- Success restores 25% health and 25 Apoptosis, so Terminus comes back small and nimble instead of instantly giant. Or restore 100 Apoptosis on success if the giant fantasy should feel stronger. Pick one after playtesting.
- Failure means death.

Balance watch:

- Area scaling from size is the strongest part. Consider a softer radius scale separate from model size, as noted in `docs/balance-checks.md`.
- Without Overcharge, Seething Rage loses a damage knob. Tune per-percent damage and Rage costs instead.

### Open questions

1. Does Undying armor use only the first 4 held charges, or all held charges with diminishing returns?
2. Should Undying keep any small move speed per charge?
3. Last Stand drain: 6%, 8%, or 10% max health per second for 5s?
4. Should ally healing count during Last Stand? 0% or 50%?
5. Decimation Blight: max stacks, tick rate, and whether it spreads on death.
6. Should the Decimation DoT use a custom buff ticker or vanilla Bleed?
7. Second Wind success: restore 25 or 100 Apoptosis?
8. If Seething Rage's Second Wind consumes Apoptosis, is shrinking after the revive acceptable for the giant fantasy?

---

## Future wiring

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

Low-risk first step: make Seething Rage disable Reanimate behind a config toggle. Then add Second Wind as the replacement once its numbers are chosen.
