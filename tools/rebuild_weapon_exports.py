"""Re-export the weapon FBXs after the manual axe offset change.

- Default: exports Converted\\terminus_unity.fbx as-is (the user moved the axe).
- Abominable: applies the same offset delta (new default matrix times the
  inverse of the old one) to the axe, saves, and exports its FBX.

Bones are never touched; only the axe object transform changes.

Run headless:
  blender -b --python tools/rebuild_weapon_exports.py
"""

import math
import os

import bpy
from mathutils import Euler, Matrix

ROOT = r"C:\Personal\projects\TerminusSurvivor"
DEFAULT_BLEND = os.path.join(ROOT, r"Converted\Default\terminus_weapon.blend")
ABOMINABLE_BLEND = os.path.join(ROOT, r"Converted\Abominable\terminus_weapon.blend")
DEFAULT_FBX = os.path.join(ROOT, r"Converted\terminus_unity.fbx")
ABOMINABLE_FBX = os.path.join(ROOT, r"Converted\Abominable\terminus_weapon_unity.fbx")

# The offset the user had before the move, for the delta.
OLD_LOCATION = (-60.0, -5.0, 80.0)
OLD_ROTATION_DEG = (-83.0, 39.0, -150.0)
# The offset the user set now in the Default blend.
NEW_LOCATION = (-55.0, -15.0, 85.0)
NEW_ROTATION_DEG = (-73.0, 43.0, -142.0)
SCALE = 0.85


def matrix(location, rotation_deg):
    rotation = Euler(tuple(math.radians(a) for a in rotation_deg), "XYZ").to_matrix().to_4x4()
    return (Matrix.Translation(location)
            @ rotation
            @ Matrix.Diagonal((SCALE, SCALE, SCALE, 1.0)))


def export(path, prepare=None):
    if prepare:
        prepare()
    armature = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    armature.data.pose_position = "POSE"
    if armature.animation_data:
        armature.animation_data.action = None
        for track in armature.animation_data.nla_tracks:
            track.mute = False
            track.is_solo = False
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False,
    )
    print("EXPORTED", path, os.path.getsize(path))


# ---- Default: the user already moved the axe, just export ----
bpy.ops.wm.open_mainfile(filepath=DEFAULT_BLEND)
export(DEFAULT_FBX)

# ---- Abominable: apply the same delta to the axe ----
bpy.ops.wm.open_mainfile(filepath=ABOMINABLE_BLEND)
delta = matrix(NEW_LOCATION, NEW_ROTATION_DEG) @ matrix(OLD_LOCATION, OLD_ROTATION_DEG).inverted()


def move_abominable_axe():
    axe = bpy.data.objects.get("TerminusAxe")
    if not axe:
        raise RuntimeError("TerminusAxe not found in the Abominable blend")
    before = axe.matrix_local.copy()
    axe.matrix_local = delta @ axe.matrix_local
    bpy.context.view_layer.update()
    print("AXE_BEFORE_LOC", tuple(round(v, 3) for v in before.to_translation()))
    print("AXE_AFTER_LOC", tuple(round(v, 3) for v in axe.matrix_local.to_translation()))
    bpy.ops.wm.save_mainfile()


export(ABOMINABLE_FBX, move_abominable_axe)
