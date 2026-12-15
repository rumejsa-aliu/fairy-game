"""
Star Lantern - Blender model for 'The Fourth Fairy'.
Run inside Blender (Scripting tab > Run) or headless:
    blender -b -P generate_star_lantern.py
Outputs StarLantern.blend + StarLantern.fbx next to this script.
Needs the three PNGs in ./tex  (StarLantern_Albedo / _Normal / _MetallicSmoothness).
"""
import bpy, bmesh, math, os
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.getcwd()
TEX = os.path.join(HERE, "tex")

# ---------- clean scene ----------
bpy.ops.wm.read_factory_settings(use_empty=True)

def add_cyl(name, r1, r2, h, z, verts=20):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=h, location=(0, 0, z))
    o = bpy.context.active_object; o.name = name; return o

def add_torus(name, major, minor, loc, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=32, minor_segments=10, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name; return o

def add_sphere(name, r, loc):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=r, location=loc)
    o = bpy.context.active_object; o.name = name; return o

def star_prism(name, radius, ratio, depth, loc, points=5):
    """Extruded n-point star standing upright (faces -Y), centred on loc."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    vs = []
    for i in range(points * 2):
        a = math.pi / 2 + i * math.pi / points
        r = radius if i % 2 == 0 else radius * ratio
        vs.append(bm.verts.new((math.cos(a) * r, -depth / 2, math.sin(a) * r)))
    face = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    moved = [v for v in ext["geom"] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, depth, 0), verts=moved)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.location = loc
    bpy.context.view_layer.objects.active = o
    bev = o.modifiers.new("Bevel", 'BEVEL')
    bev.width = 0.012; bev.segments = 2; bev.limit_method = 'ANGLE'
    return o

parts = []
parts.append(add_cyl("Base", 0.24, 0.20, 0.07, 0.035))
parts.append(add_cyl("BaseFoot", 0.20, 0.08, 0.28, 0.21))
parts.append(add_cyl("Post", 0.052, 0.040, 1.55, 1.0))
parts.append(add_torus("PostRingLow", 0.06, 0.016, (0, 0, 0.55)))
parts.append(add_torus("PostRingHigh", 0.055, 0.016, (0, 0, 1.45)))
parts.append(add_cyl("Cradle", 0.13, 0.05, 0.12, 1.84))
parts.append(star_prism("StarBody", 0.34, 0.46, 0.16, (0, 0, 2.18)))
parts.append(star_prism("StarCore", 0.17, 0.46, 0.26, (0, 0, 2.18)))
parts.append(add_torus("HaloRing", 0.44, 0.012, (0, 0, 2.18), rot=(math.radians(90), 0, 0)))
parts.append(add_sphere("Finial", 0.045, (0, 0, 2.60)))

# apply modifiers, join
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
lantern = bpy.context.active_object
lantern.name = "StarLantern"
bpy.ops.object.shade_smooth()

# ---------- UV unwrap ----------
me = lantern.data
if not me.uv_layers:
    me.uv_layers.new(name="UVMap")
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.015)
bpy.ops.object.mode_set(mode='OBJECT')

# ---------- PBR material (Principled BSDF with the three maps) ----------
mat = bpy.data.materials.new("StarLantern_Brass")
mat.use_nodes = True
nt = mat.node_tree
for n in list(nt.nodes):
    if n.type != 'OUTPUT_MATERIAL':
        nt.nodes.remove(n)
out = nt.nodes["Material Output"]
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

def img_node(fname, colorspace):
    path = os.path.join(TEX, fname)
    n = nt.nodes.new("ShaderNodeTexImage")
    n.image = bpy.data.images.load(path)
    n.image.colorspace_settings.name = colorspace
    n.image.pack()
    return n

alb = img_node("StarLantern_Albedo.png", "sRGB")
nrm = img_node("StarLantern_Normal.png", "Non-Color")
msm = img_node("StarLantern_MetallicSmoothness.png", "Non-Color")

nt.links.new(alb.outputs["Color"], bsdf.inputs["Base Color"])
nmap = nt.nodes.new("ShaderNodeNormalMap")
nmap.inputs["Strength"].default_value = 1.0
nt.links.new(nrm.outputs["Color"], nmap.inputs["Color"])
nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

sep = nt.nodes.new("ShaderNodeSeparateColor")
nt.links.new(msm.outputs["Color"], sep.inputs["Color"])
nt.links.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
inv = nt.nodes.new("ShaderNodeInvert")          # roughness = 1 - smoothness
nt.links.new(msm.outputs["Alpha"], inv.inputs["Color"])
nt.links.new(inv.outputs["Color"], bsdf.inputs["Roughness"])

lantern.data.materials.clear()
lantern.data.materials.append(mat)

# ---------- save .blend + FBX ----------
blend_path = os.path.join(HERE, "StarLantern.blend")
fbx_path = os.path.join(HERE, "StarLantern.fbx")
bpy.ops.wm.save_as_mainfile(filepath=blend_path)

bpy.ops.object.select_all(action='DESELECT')
lantern.select_set(True)
bpy.context.view_layer.objects.active = lantern
try:
    bpy.ops.preferences.addon_enable(module="io_scene_fbx")
except Exception:
    pass
bpy.ops.export_scene.fbx(
    filepath=fbx_path, use_selection=True, object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    bake_space_transform=True, mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False)

print("Exported:", blend_path, fbx_path)
print("Verts:", len(lantern.data.vertices), "Tris approx:", sum(len(p.vertices) - 2 for p in lantern.data.polygons))
