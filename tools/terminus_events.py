"""Terminus (internal name: Lazarus) Wwise event selection and FNV-1 ids."""

EVENTS = [
    # M1 Massacre Axe
    "wep_lazarus_swing_a_play",
    "wep_lazarus_swing_b_play",
    "wep_lazarus_impact_play",
    "wep_lazarus_foley_axehandling_play",
    # M2 Calamity Blast
    "lazarus_sp_calamity_fire_play",
    "lazarus_sp_calamity_impact_play",
    "lazarus_sp_calamity_tail_play",
    # Power Siphon
    "lazarus_sp_powersiphon_activate_play",
    "lazarus_sp_powersiphon_loop_play",
    "lazarus_sp_powersiphon_end_play",
    "lazarus_sp_powersiphon_impact_play",
    "lazarus_sp_powersiphon_charge_play",
    # Shatterfall
    "lazarus_sp_shatterfall_leap_play",
    "lazarus_sp_shatterfall_impact_play",
    # Unfinished Death / reanimate
    "lazarus_sp_ultimate_activation_play",
    "lazarus_sp_ultimate_forming_play",
    "lazarus_sp_ultimate_explo_play",
    # Movement and body
    "lazarus_mvt_footsteps_play",
    "lazarus_mvt_jump_play",
    "lazarus_mvt_land_play",
    "lazarus_mvt_armor_heavy_play",
]


def fnv1(text: str) -> int:
    value = 2166136261
    for char in text:
        value = (value * 16777619) & 0xFFFFFFFF
        value ^= ord(char)
    return value


if __name__ == "__main__":
    for event in EVENTS:
        print(f"{fnv1(event):10d}  0x{fnv1(event):08X}  {event}")
