"""Inspect body bones and the imported axe. Headless only."""
import bpy

WEP = r"C:\Personal\projects\TerminusSurvivor\Converted\extract\DEVICE19433_LOBBY_ASSETS_SF\SkeletalMesh3\skl_wep_terminus_skin01a_lobby.psk"

body = next(o for o in bpy.data.objects if o.type == "ARMATURE")
print("BODY_BONES", len(body.data.bones))
for b in body.data.bones:
    n = b.name.lower()
    if "wep" in n or "hand" in n or "axe" in n:
        print("BODY_BONE", b.name)

try:
    bpy.ops.preferences.addon_enable(module="bl_ext.user_default.io_scene_psk_psa")
except Exception:
    bpy.ops.preferences.addon_enable(module="io_scene_psk_psa")

bpy.ops.psk.import_file(filepath=WEP)
for o in bpy.data.objects:
    if o.type == "ARMATURE" and o != body:
        print("WEP_ARMATURE", o.name, "bones", len(o.data.bones))
        for b in list(o.data.bones)[:6]:
            print("  WEP_BONE", b.name)
    if o.type == "MESH" and "wep" in o.name.lower():
        print("WEP_MESH", o.name, "verts", len(o.data.vertices),
              "materials", [m.name if m else None for m in o.data.materials])
        print("  WEP_GROUPS", [g.name for g in o.vertex_groups][:10])
