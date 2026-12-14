"""Import the Terminus PSK + PSA, save a .blend, and render a preview.

Run headless:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --python tools/save_terminus_blend.py
"""

import math
import os

import bpy
from mathutils import Vector

ROOT = r"C:\Personal\projects\TerminusSurvivor"
PSK = os.path.join(ROOT, r"Converted\extract\TERMINUS_ASSETS_SF\SkeletalMesh3\skl_pc_terminus_skin00a.psk")
PSA = os.path.join(ROOT, r"Converted\extract\TERMINUS_ASSETS_SF\AnimSet\as_pc_terminus_skin00a.psa")
TEX_DIR = os.path.join(ROOT, r"Converted\textures\TERMINUS_ASSETS_SF\Texture2D")
OUT_BLEND = os.path.join(ROOT, r"Converted\Default\terminus_default.blend")
OUT_PNG = os.path.join(ROOT, r"Converted\Default\terminus_preview.png")

MATERIAL_MAP = [
    ("mic_acc_terminus_skin00a", "t_acc_terminus_skin00a"),
    ("mic_pc_terminus_crystal_skin00a", "t_dpl_terminus_crystal_skin00a"),
    ("mic_pc_terminus_skin00a", "t_pc_terminus_skin00a"),
]


def enable_addon():
    try:
        bpy.ops.preferences.addon_enable(module="bl_ext.user_default.io_scene_psk_psa")
    except Exception:
        bpy.ops.preferences.addon_enable(module="io_scene_psk_psa")


def load_image(file_name, non_color=False):
    path = os.path.join(TEX_DIR, file_name)
    if not os.path.isfile(path):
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
    return mat


def material_prefix(name):
    for fragment, prefix in MATERIAL_MAP:
        if fragment in name:
            return prefix
    return None


def setup_scene():
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.context.scene.render.fps = 30
    enable_addon()
    bpy.ops.psk.import_file(filepath=PSK)

    armature = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")

    for i, slot in enumerate(mesh.data.materials):
        if not slot:
            continue
        prefix = material_prefix(slot.name)
        if prefix:
            mesh.data.materials[i] = build_material(slot, prefix)

    for obj in bpy.data.objects:
        obj.select_set(False)
    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    bpy.ops.psa.import_all(filepath=PSA)

    # Split by material so each object has one textured material.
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

    # Stash every action in its own NLA track.
    animation_data = armature.animation_data_create()
    animation_data.action = None
    start_frame = int(min(a.frame_range[0] for a in bpy.data.actions))
    for action in bpy.data.actions:
        track = animation_data.nla_tracks.new()
        track.name = action.name
        strip = track.strips.new(action.name, start_frame, action)
        strip.name = action.name
        track.mute = True

    # Show the idle pose.
    idle = next((a for a in bpy.data.actions if "idle" in a.name.lower()), None)
    if idle:
        animation_data.action = idle
    bpy.context.scene.frame_set(1)
    return armature


def render_preview():
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    points = []
    for obj in meshes:
        for corner in obj.bound_box:
            points.append(obj.matrix_world @ Vector(corner))
    low = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
    high = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
    center = (low + high) * 0.5
    size = max((high - low).x, (high - low).y, (high - low).z)

    cam_data = bpy.data.cameras.new("PreviewCamera")
    cam = bpy.data.objects.new("PreviewCamera", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    direction = Vector((1.0, -1.6, 0.5)).normalized()
    cam.location = center + direction * size * 2.2
    look = center - cam.location
    cam.rotation_euler = look.to_track_quat("-Z", "Y").to_euler()
    cam_data.lens = 50
    bpy.context.scene.camera = cam

    key = bpy.data.objects.new("KeyLight", bpy.data.lights.new("KeyLight", "SUN"))
    key.data.energy = 4.0
    key.rotation_euler = (math.radians(55), 0, math.radians(35))
    bpy.context.scene.collection.objects.link(key)

    fill = bpy.data.objects.new("FillLight", bpy.data.lights.new("FillLight", "SUN"))
    fill.data.energy = 2.0
    fill.rotation_euler = (math.radians(70), 0, math.radians(-140))
    bpy.context.scene.collection.objects.link(fill)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 800
    scene.render.resolution_y = 800
    scene.render.film_transparent = False
    scene.render.filepath = OUT_PNG
    bpy.ops.render.render(write_still=True)


setup_scene()
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
print("SAVED", OUT_BLEND)
render_preview()
print("PREVIEW", OUT_PNG)
