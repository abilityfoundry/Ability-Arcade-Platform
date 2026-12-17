"""
Builds the cartoon pointing glove used by the headset's controller ray.

  Blender --background --python Tools/Blender/pointing_glove.py -- <out.fbx> [<preview_dir>]

Everything is generated, so size, pose and colours are edited here and re-run.
Coordinates below are written in Unity space (x right, y up, z forward, metres):
the index fingertip sits on the origin and points along +z, the back of the hand
faces +y, the thumb is on -x (a right hand). to_blender() converts.
"""
import bpy, bmesh, math, os, sys
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_FBX = argv[0] if argv else "/tmp/PointingGlove.fbx"
PREVIEW = argv[1] if len(argv) > 1 else None

# Colours are sRGB values as you would pick them. They are written to the FBX
# unchanged (colors_type LINEAR means "no conversion"); the Unity shader converts
# them for linear rendering. Blender's own preview therefore looks paler.
GLOVE = (1.0, 0.84, 0.38)
CUFF = (0.93, 0.55, 0.28)
OUTLINE = (0.32, 0.20, 0.10)
OUTLINE_WIDTH = 0.0011


def to_blender(x, y, z):
    # Unity (x, y up, z forward) -> Blender (x, -z?, ...). Unity is left-handed,
    # Blender right-handed; the FBX export below flips back.
    return Vector((x, z, y))


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def chain(meta, points, radius):
    """Balls along a polyline, close enough to fuse into one smooth limb."""
    for a, b in zip(points, points[1:]):
        a, b = Vector(a), Vector(b)
        steps = max(2, int((b - a).length / (radius * 0.45)))
        for i in range(steps + 1):
            p = a.lerp(b, i / steps)
            el = meta.elements.new(type='BALL')
            el.co = to_blender(*p)
            el.radius = radius
            el.stiffness = 2.0


def ellipsoid(meta, center, size):
    el = meta.elements.new(type='ELLIPSOID')
    el.co = to_blender(*center)
    el.radius = 1.0
    # ELLIPSOID size is per Blender axis.
    el.size_x, el.size_y, el.size_z = size[0], size[2], size[1]
    el.stiffness = 2.0


# ---- glove body as one metaball surface --------------------------------------
mb = bpy.data.metaballs.new("GloveMeta")
mb.resolution = 0.0021
mb.render_resolution = 0.0021
mb.threshold = 0.6
body_obj = bpy.data.objects.new("Glove", mb)
scene.collection.objects.link(body_obj)

for x in (-0.014, -0.002, 0.010, 0.020):                                  # palm: a soft mitt
    chain(mb, [(x, -0.004, -0.098), (x, -0.003, -0.066)], 0.019)
chain(mb, [(-0.010, 0.000, -0.064), (-0.010, 0.002, -0.036), (-0.010, 0.002, -0.006)], 0.0135)  # index
for x, drop in ((0.003, 0.0), (0.014, 0.001), (0.024, 0.003)):            # curled fingers
    chain(mb, [(x, -0.001, -0.064), (x, -0.006, -0.051 - drop), (x, -0.016, -0.048 - drop), (x, -0.020, -0.060)], 0.0125)
chain(mb, [(-0.024, -0.008, -0.090), (-0.027, -0.006, -0.072), (-0.021, -0.008, -0.058)], 0.0128)  # thumb, along the index
chain(mb, [(0.002, -0.004, -0.100), (0.002, -0.004, -0.112)], 0.024)   # wrist into cuff

bpy.context.view_layer.objects.active = body_obj
body_obj.select_set(True)
bpy.ops.object.convert(target='MESH')
body = bpy.context.view_layer.objects.active
body.name = "Glove"
# Metaball meshes carry small ripples; smooth them into clean cartoon curves.
smooth = body.modifiers.new("Smooth", 'SMOOTH'); smooth.factor = 0.8; smooth.iterations = 6
bpy.context.view_layer.objects.active = body
bpy.ops.object.modifier_apply(modifier=smooth.name)

# ---- cuff: a flattened, flared ring ------------------------------------------
bpy.ops.mesh.primitive_torus_add(major_radius=0.029, minor_radius=0.0085,
                                 major_segments=40, minor_segments=14)
cuff = bpy.context.view_layer.objects.active
cuff.name = "Cuff"
cuff.rotation_euler = (math.radians(90), 0, 0)      # ring axis along Unity z
cuff.scale = (1.0, 0.72, 1.0)
cuff.location = to_blender(0.002, -0.004, -0.114)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def paint(obj, base, light_dir=(0.25, 0.9, 0.35)):
    """Toon shading baked into vertex colours, lit from above and in front, so an
    unlit shader still reads as a rounded 3D glove."""
    me = obj.data
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    for p in me.polygons:
        p.use_smooth = True
    light = to_blender(*light_dir).normalized()
    attr = me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    for v in me.vertices:
        d = max(0.0, v.normal.dot(light))
        band = 0.78 if d < 0.25 else (0.92 if d < 0.65 else 1.04)   # three soft toon bands
        shade = band + 0.06 * d
        attr.data[v.index].color = (min(1, base[0] * shade), min(1, base[1] * shade), min(1, base[2] * shade), 1.0)
    me.color_attributes.active_color = attr


for o in (body, cuff):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth()
    paint(o, GLOVE if o is body else CUFF)

# ---- join, then add an inverted-hull outline ----------------------------------
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True); cuff.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
glove = bpy.context.view_layer.objects.active
glove.name = "PointingGlove"

# The ray starts at the local origin, so the index fingertip goes exactly there.
verts = glove.data.vertices
tip_y = max(v.co.y for v in verts)                       # Blender y = Unity z (forward)
near = [v.co for v in verts if v.co.y > tip_y - 0.002]
cx = sum(c.x for c in near) / len(near); cz = sum(c.z for c in near) / len(near)
for v in verts:
    v.co -= Vector((cx, tip_y, cz))

outline = glove.copy(); outline.data = glove.data.copy(); outline.name = "Outline"
scene.collection.objects.link(outline)
me = outline.data
bm = bmesh.new(); bm.from_mesh(me)
for v in bm.verts:
    v.co += v.normal * OUTLINE_WIDTH
bmesh.ops.reverse_faces(bm, faces=bm.faces)
bm.to_mesh(me); bm.free()
col = me.color_attributes.active_color
for c in col.data:
    c.color = (*OUTLINE, 1.0)
bpy.ops.object.select_all(action='DESELECT')
glove.select_set(True); outline.select_set(True)
bpy.context.view_layer.objects.active = glove
bpy.ops.object.join()
glove = bpy.context.view_layer.objects.active
glove.name = "PointingGlove"
mat = bpy.data.materials.new("PointingGlove")
glove.data.materials.clear(); glove.data.materials.append(mat)

tris = sum(len(p.vertices) - 2 for p in glove.data.polygons)
xs = [v.co.x for v in glove.data.vertices]; ys = [v.co.y for v in glove.data.vertices]; zs = [v.co.z for v in glove.data.vertices]
print("[glove] triangles=%d  blender bounds x[%.3f,%.3f] y[%.3f,%.3f] z[%.3f,%.3f]" % (tris, min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)))

# ---- export ------------------------------------------------------------------
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
bpy.ops.object.select_all(action='DESELECT'); glove.select_set(True)
# Unity reads the FBX axis system and converts it back, so the export axis options
# alone cannot turn the model. Measured on import (PointingGloveModelTests), it
# arrives turned half round about up; turn the mesh by the same before writing.
half_turn = Matrix.Rotation(math.pi, 4, 'Z')
glove.data.transform(half_turn)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_UNITS', axis_forward='Y', axis_up='Z',
                         bake_space_transform=True, mesh_smooth_type='FACE',
                         colors_type='LINEAR', use_mesh_modifiers=True, add_leaf_bones=False)
glove.data.transform(half_turn.inverted())
print("[glove] wrote", OUT_FBX)
if PREVIEW:
    # Keep the editable .blend with the previews, never next to the FBX in Assets.
    os.makedirs(PREVIEW, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(PREVIEW, "PointingGlove.blend"))

# ---- optional preview renders -------------------------------------------------
if PREVIEW:
    os.makedirs(PREVIEW, exist_ok=True)
    scene.view_settings.view_transform = 'Standard'
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'FLAT'
    scene.display.shading.color_type = 'VERTEX'
    scene.display.shading.show_backface_culling = True
    scene.render.resolution_x = scene.render.resolution_y = 640
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new("W"); scene.world.color = (0.12, 0.2, 0.32)
    cam_data = bpy.data.cameras.new("Cam"); cam_data.type = 'ORTHO'; cam_data.ortho_scale = 0.16
    cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam); scene.camera = cam
    target = to_blender(0, 0, -0.06)
    for name, eye in (("side", (-0.3, 0.05, -0.06)), ("top", (0.0, 0.3, -0.06)), ("three_quarter", (-0.22, 0.2, 0.12))):
        cam.location = to_blender(*eye)
        cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Z').to_euler()
        scene.render.filepath = os.path.join(PREVIEW, name + ".png")
        bpy.ops.render.render(write_still=True)
    print("[glove] previews in", PREVIEW)
