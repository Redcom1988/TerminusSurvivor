"""Inspect the imported Terminus PSK. Headless only."""
import bpy

PSK = r"C:\Personal\projects\TerminusSurvivor\Converted\extract\TERMINUS_ASSETS_SF\SkeletalMesh3\skl_pc_terminus_skin00a.psk"
ARMS = r"C:\Personal\projects\TerminusSurvivor\Converted\extract\TERMINUS_ASSETS_SF\SkeletalMesh3\skl_pc_terminus_arms_skin00a.psk"

try:
    bpy.ops.preferences.addon_enable(module="bl_ext.user_default.io_scene_psk_psa")
except Exception:
    bpy.ops.preferences.addon_enable(module="io_scene_psk_psa")

bpy.ops.wm.read_homefile(use_empty=True)
bpy.ops.psk.import_file(filepath=PSK)
print("=== AFTER BODY ===")
for o in bpy.data.objects:
    print("OBJECT", o.name, o.type, "parent=", o.parent.name if o.parent else None)
    if o.type == "MESH":
        print("  verts", len(o.data.vertices), "materials", [m.name if m else None for m in o.data.materials])
        print("  groups", len(o.vertex_groups), o.vertex_groups[:5])
    if o.type == "ARMATURE":
        print("  bones", len(o.data.bones), [b.name for b in o.data.bones[:8]])

bpy.ops.psk.import_file(filepath=ARMS)
print("=== AFTER ARMS ===")
for o in bpy.data.objects:
    print("OBJECT", o.name, o.type, "parent=", o.parent.name if o.parent else None)
    if o.type == "MESH":
        print("  verts", len(o.data.vertices), "materials", [m.name if m else None for m in o.data.materials])
    if o.type == "ARMATURE":
        print("  bones", len(o.data.bones))
