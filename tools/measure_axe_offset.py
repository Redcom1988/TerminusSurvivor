"""Measure the axe position relative to the hand in a weapon blend.

Usage:
  blender -b <file.blend> --python tools/measure_axe_offset.py
"""

import bpy
from mathutils import Vector

scene = bpy.context.scene

axe = next((o for o in bpy.data.objects
            if o.type == "MESH" and ("Axe" in o.name or "wep" in o.name.lower())), None)
arm = None
if axe:
    for modifier in axe.modifiers:
        if modifier.type == "ARMATURE" and modifier.object:
            arm = modifier.object
            break
if not arm:
    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)

print("FILE", bpy.data.filepath)
print("AXE", axe.name if axe else None, "ARM", arm.name if arm else None)
if axe:
    for group in axe.vertex_groups:
        weights = []
        for vertex in axe.data.vertices:
            for element in vertex.groups:
                if element.group == group.index:
                    weights.append(element.weight)
        if weights:
            print("GROUP", group.name, "verts", len(weights),
                  "min", round(min(weights), 2), "max", round(max(weights), 2),
                  "avg", round(sum(weights) / len(weights), 2))

action = bpy.data.actions.get("fire_01")
if arm and arm.animation_data and action:
    arm.animation_data.action = action
    slots = list(action.slots)
    if slots:
        arm.animation_data.action_slot = slots[0]

for frame in (1, 20, 40):
    scene.frame_set(frame)
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = axe.evaluated_get(depsgraph)
    mesh = evaluated.to_mesh()
    center = evaluated.matrix_world @ (sum((v.co for v in mesh.vertices), Vector()) / len(mesh.vertices))
    evaluated.to_mesh_clear()
    hand = arm.pose.bones.get("r_hand")
    hand_world = arm.matrix_world @ hand.matrix.to_translation()
    print("FRAME", frame, "hand_to_axe", round((hand_world - center).length, 2),
          "axe_center", tuple(round(v, 1) for v in center))
