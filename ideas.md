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

### Current recommendation

- Keep Reanimate as the base passive for Undying, Crush, and Decimation.
- For Seething Rage, replace Reanimate with **Dying Stand**.
- Keep Undying as the charge-based armor and speed talent. Do not give it a second revive unless Reanimate is also removed from it.
- Do not have both a free Reanimate and Undying Will on the same build. Pick one death mechanic per build.

---

## Future wiring

Right now `TerminusApoptosis.TryInterceptLethal` and `FixedUpdate` hold the whole Reanimate sequence. Split death behavior into a separate strategy later.

| Mode | Owner | Behavior |
| --- | --- | --- |
| 0 | Default | Current Reanimate |
| 1 | Seething Rage | Disable Reanimate. No special death state. |
| 2 | Seething Rage option | Dying Stand |
| 3 | Undying option | Undying Will |

Suggested config shape:

- `[Gameplay] SeethingRageDeathMode` as an int or enum.
- Tuning fields for each mode: duration, drain per second, damage reduction, exit health, Undying Will bonuses.
- The active talent picks the default mode. The config can override it for testing.
- Add a client visual event through `NetVfxSpawn` for the new state, as Reanimate already does.
- Keep one death interceptor so Reanimate, Dying Stand, and Undying Will cannot both trigger on the same lethal hit.

Low-risk first step: make Seething Rage disable Reanimate behind a config toggle. Then add Dying Stand as the replacement once its numbers are chosen.
