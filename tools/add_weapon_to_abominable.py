"""Add the verified axe from terminus_weapon.blend to the Abominable body and
re-export its FBX.

The axe object is appended as-is, so its placement matches the file the user
verified. Only the armature modifier and parent are re-pointed at the
Abominable rig.

Run headless:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --python tools\\add_weapon_to_abominable.py
"""

import os

import bpy

ROOT = r"C:\Personal\projects\TerminusSurvivor"
ABOMINABLE_BLEND = os.path.join(ROOT, r"Converted\Abominable\terminus_abominable.blend")
WEAPON_BLEND = os.path.join(ROOT, r"Converted\Abominable\terminus_weapon.blend")
OUT_FBX = os.path.join(ROOT, r"Converted\Abominable\terminus_abominable_unity.fbx")
AXE_OBJECT = "TerminusAxe"
AXE_MATERIAL = "mat_wep_terminus_skin02a"


def main():
    bpy.ops.wm.open_mainfile(filepath=ABOMINABLE_BLEND)
    character = next(o for o in bpy.data.objects if o.type == "ARMATURE")

    bpy.ops.wm.append(
        directory=WEAPON_BLEND + "/Object/",
        filename=AXE_OBJECT,
        link=False,
    )
    bpy.ops.wm.append(
        directory=WEAPON_BLEND + "/Material/",
        filename=AXE_MATERIAL,
        link=False,
    )

    axe = bpy.data.objects.get(AXE_OBJECT)
    if not axe:
        raise RuntimeError("Axe object was not appended")

    world = axe.matrix_world.copy()
    axe.parent = character
    axe.matrix_parent_inverse = character.matrix_world.inverted()
    axe.matrix_world = world

    for modifier in axe.modifiers:
        if modifier.type == "ARMATURE":
            modifier.object = character
            modifier.use_deform_preserve_volume = True

    print("AXE", axe.name, "parent", axe.parent.name,
          "verts", len(axe.data.vertices),
          "materials", [m.name if m else None for m in axe.data.materials],
          "groups", [g.name for g in axe.vertex_groups])

    character.data.pose_position = "POSE"
    if character.animation_data:
        character.animation_data.action = None
    bpy.ops.wm.save_as_mainfile(filepath=ABOMINABLE_BLEND)
    print("SAVED", ABOMINABLE_BLEND)

    if character.animation_data:
        for track in character.animation_data.nla_tracks:
            track.mute = False
            track.is_solo = False

    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=False,
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False,
    )
    print("EXPORTED", OUT_FBX, os.path.getsize(OUT_FBX))


main()
