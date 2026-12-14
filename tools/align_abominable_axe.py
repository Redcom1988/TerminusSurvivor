"""Rebuild the Abominable axe so its placement matches the Default axe.

Default setup: axe vertices in character space, and the offset lives on the
object transform (loc -60,-5,80, Euler XYZ -83,39,-150, scale 0.85).
This script imports the skin02a weapon fresh and applies the same setup.

Run headless:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --python tools\\align_abominable_axe.py
"""

import math
import os

import bpy
from mathutils import Euler, Matrix

ROOT = r"C:\Personal\projects\TerminusSurvivor"
ABOMINABLE_BLEND = os.path.join(ROOT, r"Converted\Abominable\terminus_weapon.blend")
WEP_PSK = os.path.join(ROOT, r"Converted\extract\DEVICE19433_LOBBY_ASSETS_SF\SkeletalMesh3\skl_wep_terminus_skin02a_lobby.psk")
TEX_DIR = os.path.join(ROOT, r"Converted\textures\DEVICE19433_LOBBY_ASSETS_SF\Texture2D")
OUT_FBX = os.path.join(ROOT, r"Converted\Abominable\terminus_weapon_unity.fbx")
BONE = "r_wep_root_bn"
AXE_NAME = "TerminusAxe"
MAT_NAME = "mat_wep_terminus_skin02a"

# Same offset as Converted\Default\terminus_weapon.blend.
OFFSET_LOCATION = (-60.0, -5.0, 80.0)
OFFSET_ROTATION_DEG = (-83.0, 39.0, -150.0)
OFFSET_SCALE = 0.85


def offset_matrix():
    rotation = Euler(tuple(math.radians(a) for a in OFFSET_ROTATION_DEG), "XYZ").to_matrix().to_4x4()
    return (Matrix.Translation(OFFSET_LOCATION)
            @ rotation
            @ Matrix.Diagonal((OFFSET_SCALE, OFFSET_SCALE, OFFSET_SCALE, 1.0)))


def build_material():
    mat = bpy.data.materials.get(MAT_NAME) or bpy.data.materials.new(MAT_NAME)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (600, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (300, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.location = (-700, 0)

    def image_node(file_name, non_color, x, y):
        img = bpy.data.images.load(os.path.join(TEX_DIR, file_name), check_existing=True)
        if non_color:
            img.colorspace_settings.name = "Non-Color"
        node = nt.nodes.new("ShaderNodeTexImage")
        node.location = (x, y)
        node.image = img
        nt.links.new(uv.outputs["UV"], node.inputs["Vector"])
        return node

    diff = image_node("t_wep_terminus_skin02a_1p_diff.png", False, -400, 200)
    nt.links.new(diff.outputs["Color"], bsdf.inputs["Base Color"])
    nrm = image_node("t_wep_terminus_skin02a_1p_nrm.png", True, -400, -100)
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nmap.location = (-100, -100)
    nt.links.new(nrm.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    spc = image_node("t_wep_terminus_skin02a_1p_spc.png", True, -400, -400)
    if "Specular IOR Level" in bsdf.inputs:
        nt.links.new(spc.outputs["Color"], bsdf.inputs["Specular IOR Level"])
    return mat


def main():
    bpy.ops.wm.open_mainfile(filepath=ABOMINABLE_BLEND)

    existing = bpy.data.objects.get(AXE_NAME)
    if existing:
        bpy.data.objects.remove(existing, do_unlink=True)

    character = next(o for o in bpy.data.objects
                     if o.type == "ARMATURE"
                     and any(m.type == "ARMATURE" and m.object == o
                             for mesh in bpy.data.objects if mesh.type == "MESH"
                             for m in mesh.modifiers))

    try:
        bpy.ops.preferences.addon_enable(module="bl_ext.user_default.io_scene_psk_psa")
    except Exception:
        bpy.ops.preferences.addon_enable(module="io_scene_psk_psa")
    bpy.ops.psk.import_file(filepath=WEP_PSK)

    weapon_armature = next(o for o in bpy.data.objects
                           if o.type == "ARMATURE" and o != character)
    weapon_mesh = next(o for o in bpy.data.objects
                       if o.type == "MESH" and "wep_terminus" in o.name.lower())

    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = weapon_mesh.evaluated_get(depsgraph)
    evaluated_mesh = evaluated.to_mesh()
    mesh = evaluated_mesh.copy()
    mesh.name = AXE_NAME
    character_inverse = character.matrix_world.inverted()
    for vertex in mesh.vertices:
        vertex.co = character_inverse @ (evaluated.matrix_world @ vertex.co)
    evaluated.to_mesh_clear()

    mesh.materials.clear()
    mesh.materials.append(build_material())

    obj = bpy.data.objects.new(AXE_NAME, mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent = character
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.matrix_local = offset_matrix()

    group = obj.vertex_groups.new(name=BONE)
    group.add(list(range(len(mesh.vertices))), 1.0, "REPLACE")
    modifier = obj.modifiers.new("TerminusHandSkin", "ARMATURE")
    modifier.object = character
    modifier.use_deform_preserve_volume = True

    weapon_armature_data = weapon_armature.data
    bpy.data.objects.remove(weapon_mesh, do_unlink=True)
    bpy.data.objects.remove(weapon_armature, do_unlink=True)
    bpy.data.armatures.remove(weapon_armature_data)

    bpy.context.view_layer.update()
    print("REBUILT", obj.name, "verts", len(mesh.vertices),
          "matrix_local", [round(v, 3) for row in obj.matrix_local for v in row])

    bpy.ops.wm.save_mainfile()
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
