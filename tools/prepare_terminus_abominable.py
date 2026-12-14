"""Build the Abominable (skin02a) Terminus body: import PSK + PSA, split by
material, save a blend, and export an FBX with every NLA-baked clip.

Run headless:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --python tools\\prepare_terminus_abominable.py
"""

import os
import sys

import bpy

ROOT = r"C:\Personal\projects\TerminusSurvivor"
PSK = os.path.join(ROOT, r"Converted\extract\TERMINUS_ASSETS_SF\SkeletalMesh3\skl_pc_terminus_skin02a.psk")
PSA = os.path.join(ROOT, r"Converted\extract\TERMINUS_ASSETS_SF\AnimSet\as_pc_terminus_skin00a.psa")
TEX_DIR = os.path.join(ROOT, r"Converted\textures\TERMINUS_ASSETS_SF\Texture2D")
OUT_BLEND = os.path.join(ROOT, r"Converted\Abominable\terminus_abominable.blend")
OUT_FBX = os.path.join(ROOT, r"Converted\Abominable\terminus_abominable_unity.fbx")

# material name fragment -> texture prefix, object name. First match wins.
MATERIAL_MAP = [
    ("id2", "t_pc_terminus_id2_skin02a", "TerminusHead"),
    ("acc", "t_pc_terminus_id2_skin02a", "TerminusHead"),
    ("crystal", "t_dpl_terminus_crystal_skin02a", "TerminusCrystal"),
    ("mic_pc_terminus", "t_pc_terminus_id1_skin02a", "TerminusBody"),
]


def fail(message):
    print("ERROR:", message)
    sys.exit(1)


def enable_addon():
    try:
        bpy.ops.preferences.addon_enable(module="bl_ext.user_default.io_scene_psk_psa")
    except Exception:
        try:
            bpy.ops.preferences.addon_enable(module="io_scene_psk_psa")
        except Exception as exc:
            fail("PSK/PSA add-on is not installed: %s" % exc)


def load_image(file_name, non_color=False):
    path = os.path.join(TEX_DIR, file_name)
    if not os.path.isfile(path):
        print("missing texture:", path)
        return None
    image = bpy.data.images.load(path, check_existing=True)
    if non_color:
        image.colorspace_settings.name = "Non-Color"
    return image


def build_material(source, tex_prefix):
    mat = bpy.data.materials.new(name=source.name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    output = nt.nodes.new("ShaderNodeOutputMaterial")
    output.location = (600, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (300, 0)
    nt.links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])

    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.location = (-700, 0)

    diffuse = load_image(tex_prefix + "_diff.png")
    normal = load_image(tex_prefix + "_nrm.png", non_color=True)
    specular = load_image(tex_prefix + "_spc.png", non_color=True)

    if diffuse:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.location = (-400, 200)
        tex.image = diffuse
        nt.links.new(uv.outputs["UV"], tex.inputs["Vector"])
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if normal:
        ntex = nt.nodes.new("ShaderNodeTexImage")
        ntex.location = (-400, -100)
        ntex.image = normal
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.location = (-100, -100)
        nt.links.new(uv.outputs["UV"], ntex.inputs["Vector"])
        nt.links.new(ntex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    if specular:
        stex = nt.nodes.new("ShaderNodeTexImage")
        stex.location = (-400, -400)
        stex.image = specular
        nt.links.new(uv.outputs["UV"], stex.inputs["Vector"])
        if "Specular IOR Level" in bsdf.inputs:
            nt.links.new(stex.outputs["Color"], bsdf.inputs["Specular IOR Level"])
        elif "Specular" in bsdf.inputs:
            nt.links.new(stex.outputs["Color"], bsdf.inputs["Specular"])

    return mat


def material_entry(material_name):
    for fragment, prefix, object_name in MATERIAL_MAP:
        if fragment in material_name:
            return prefix, object_name
    return None, material_name


def main():
    if not os.path.isfile(PSK):
        fail("PSK not found: " + PSK)
    if not os.path.isfile(PSA):
        fail("PSA not found: " + PSA)

    enable_addon()
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.context.scene.render.fps = 30

    print("Importing PSK ...")
    if "FINISHED" not in bpy.ops.psk.import_file(filepath=PSK):
        fail("PSK import failed")

    armature = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    mesh = next((o for o in bpy.data.objects if o.type == "MESH"), None)
    if armature is None or mesh is None:
        fail("PSK import made no armature or mesh")

    for i, slot in enumerate(mesh.data.materials):
        name = slot.name if slot else "material_%d" % i
        prefix, _ = material_entry(name)
        if prefix:
            mesh.data.materials[i] = build_material(slot, prefix)

    print("Importing PSA ...")
    for obj in bpy.data.objects:
        obj.select_set(False)
    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    if "FINISHED" not in bpy.ops.psa.import_all(filepath=PSA):
        fail("PSA import failed")

    print("Bones:", len(armature.data.bones), "Actions:", len(bpy.data.actions))

    # Split the body so every renderer has exactly one material.
    bpy.context.view_layer.objects.active = mesh
    mesh.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.separate(type="MATERIAL")
    bpy.ops.object.mode_set(mode="OBJECT")

    for obj in [o for o in bpy.data.objects if o.type == "MESH"]:
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.material_slot_remove_unused()
        obj.select_set(False)
        if obj.data.materials and obj.data.materials[0]:
            _, object_name = material_entry(obj.data.materials[0].name)
            if object_name:
                obj.name = object_name
        print("SPLIT", obj.name, [m.name if m else None for m in obj.data.materials])

    # One NLA track per action so the FBX exporter bakes every clip.
    animation_data = armature.animation_data_create()
    animation_data.action = None
    start_frame = int(min(a.frame_range[0] for a in bpy.data.actions))
    for action in bpy.data.actions:
        track = animation_data.nla_tracks.new()
        track.name = action.name
        strip = track.strips.new(action.name, start_frame, action)
        strip.name = action.name
        track.mute = True
    print("NLA tracks:", len(animation_data.nla_tracks))

    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print("SAVED", OUT_BLEND)

    for track in animation_data.nla_tracks:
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
