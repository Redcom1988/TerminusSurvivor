"""Bake the Terminus axe onto the body rig at the r_wep_root_bn socket.

Follows DrogozSurvivor's combine_drogoz_weapon_baked.py: the weapon armature is
bone-parented to the socket, then the evaluated (skinned) mesh is baked into
character space with one vertex group.

Run headless:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b Converted\\Default\\terminus_default.blend --python tools\\bake_terminus_weapon.py
"""

import os

import bpy
import mathutils
from mathutils import Matrix

ROOT = r"C:\Personal\projects\TerminusSurvivor"
WEP_PSK = os.path.join(ROOT, r"Converted\extract\DEVICE19433_LOBBY_ASSETS_SF\SkeletalMesh3\skl_wep_terminus_skin02a_lobby.psk")
TEX_DIR = os.path.join(ROOT, r"Converted\textures\DEVICE19433_LOBBY_ASSETS_SF\Texture2D")
OUT_BLEND = os.path.join(ROOT, r"Converted\Abominable\terminus_weapon.blend")
OUT_FBX = os.path.join(ROOT, r"Converted\terminus_unity.fbx")
BONE = "r_wep_root_bn"
WEP_MESH_NAME = "TerminusAxe"
MAT_NAME = "mat_wep_terminus_skin02a"


def enable_addon():
    try:
        bpy.ops.preferences.addon_enable(module="bl_ext.user_default.io_scene_psk_psa")
    except Exception:
        bpy.ops.preferences.addon_enable(module="io_scene_psk_psa")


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
    character = next(o for o in bpy.data.objects if o.type == "ARMATURE")

    # Character at rest, no action.
    character.data.pose_position = "REST"
    if character.animation_data:
        character.animation_data.action = None
    for pose_bone in character.pose.bones:
        pose_bone.matrix_basis = Matrix.Identity(4)

    enable_addon()
    bpy.ops.psk.import_file(filepath=WEP_PSK)

    weapon_armature = next(o for o in bpy.data.objects
                          if o.type == "ARMATURE" and o != character)
    weapon_mesh = next(o for o in bpy.data.objects
                       if o.type == "MESH" and "wep_terminus" in o.name.lower())

    # Re-fetch the bone: the PSK import invalidates earlier data references.
    socket = character.data.bones.get(BONE)
    bpy.context.view_layer.update()
    socket_world = character.matrix_world @ socket.matrix_local
    position, rotation, scale = socket_world.decompose()
    weapon_source_scale = weapon_armature.matrix_world.to_scale().x
    print("SOCKET_WORLD pos", tuple(round(v, 3) for v in position),
          "scale", tuple(round(v, 3) for v in scale),
          "weapon_source_scale", round(weapon_source_scale, 4))

    desired_world = (Matrix.Translation(position)
                     @ rotation.to_matrix().to_4x4()
                     @ Matrix.Scale(weapon_source_scale, 4))
    weapon_armature.parent = character
    weapon_armature.parent_type = "BONE"
    weapon_armature.parent_bone = BONE
    weapon_armature.matrix_world = desired_world
    bpy.context.view_layer.update()

    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = weapon_mesh.evaluated_get(depsgraph)
    evaluated_mesh = evaluated.to_mesh()
    mesh = evaluated_mesh.copy()
    mesh.name = WEP_MESH_NAME
    character_inverse = character.matrix_world.inverted()
    for vertex in mesh.vertices:
        vertex.co = character_inverse @ (evaluated.matrix_world @ vertex.co)
    evaluated.to_mesh_clear()

    material = build_material()
    mesh.materials.clear()
    mesh.materials.append(material)

    obj = bpy.data.objects.new(WEP_MESH_NAME, mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent = character
    obj.matrix_parent_inverse = character.matrix_world.inverted()
    group = obj.vertex_groups.new(name=BONE)
    group.add(list(range(len(mesh.vertices))), 1.0, "REPLACE")
    modifier = obj.modifiers.new("TerminusHandSkin", "ARMATURE")
    modifier.object = character
    modifier.use_deform_preserve_volume = True

    # Remove the source weapon objects.
    weapon_armature_data = weapon_armature.data
    bpy.data.objects.remove(weapon_mesh, do_unlink=True)
    bpy.data.objects.remove(weapon_armature, do_unlink=True)
    bpy.data.armatures.remove(weapon_armature_data)

    bpy.context.view_layer.update()
    print("BAKED", obj.name, "verts", len(mesh.vertices), "polys", len(mesh.polygons))

    # Check where the axe lands relative to the hand at rest.
    hand = character.pose.bones.get("r_hand")
    if hand:
        hand_world = character.matrix_world @ hand.matrix.to_translation()
        axe_center = character.matrix_world @ (sum((v.co for v in mesh.vertices), mathutils.Vector()) / len(mesh.vertices))
        print("HAND_TO_AXE", round((hand_world - axe_center).length, 3))

    # Editable file: pose mode, NLA muted.
    character.data.pose_position = "POSE"
    if character.animation_data:
        character.animation_data.action = None
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print("SAVED", OUT_BLEND)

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
