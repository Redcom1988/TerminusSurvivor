"""Render a preview of the saved Terminus blend.

Run headless:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b "Converted\\terminus.blend" --python tools/render_terminus_preview.py
"""

import math
import os

import bpy
from mathutils import Vector

ROOT = r"C:\Personal\projects\TerminusSurvivor"
OUT_PNG = os.path.join(ROOT, r"Converted\Default\terminus_preview.png")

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
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 800
scene.render.resolution_y = 800
scene.render.filepath = OUT_PNG
bpy.ops.render.render(write_still=True)
print("PREVIEW", OUT_PNG)
