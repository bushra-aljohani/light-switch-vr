# Light Switch - Blender helpers (procedural modelling). Loaded with exec() by each asset script.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

OUT_DIR = r"C:\Users\Bushr\CS732_Final\Assets\_Project\Art\Models"


def collection(name, clear=True):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    if clear:
        for o in list(col.objects):
            me = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if me is not None and me.users == 0:
                bpy.data.meshes.remove(me)
    return col


def finish(bm, name, col, origin=(0, 0, 0), smooth=True):
    """bmesh -> object in collection. Fixes normals, smooth shading, origin at `origin` (world)."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = smooth
    o = Vector(origin)
    if o.length > 0:
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=-o)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    obj.location = o
    col.objects.link(obj)
    return obj


def new_bm():
    bm = bmesh.new()
    bm.loops.layers.uv.new("UVMap")
    return bm


def sphere(bm, center, radii, segs=16, rings=10):
    """UV sphere scaled to an ellipsoid (radii = (rx, ry, rz)) at center."""
    m = Matrix.Translation(Vector(center)) @ Matrix.Diagonal(Vector((radii[0], radii[1], radii[2], 1.0)))
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0, matrix=m, calc_uvs=True)


def icosphere(bm, center, radius, subdiv=1):
    m = Matrix.Translation(Vector(center))
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius, matrix=m, calc_uvs=True)


def catmull(points, per_seg=6):
    """Smooth path through control points (Catmull-Rom)."""
    pts = [Vector(p) for p in points]
    ext = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
    out = []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
        for s in range(per_seg):
            t = s / per_seg
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1])
    return out


def lerp_radii(path, r0, r1, power=1.0):
    n = len(path) - 1
    return [r0 + (r1 - r0) * ((i / n) ** power) for i in range(n + 1)]


def tube(bm, path, radii, sides=8, u_start=0.0, u_scale=1.0, cap_start=False, cap_end=True):
    """Tapered tube along `path`. UV: u = u_start + distance*u_scale, v around. Returns (u_values, last_ring_verts)."""
    n = len(path)
    # frames by parallel transport
    tans = []
    for i in range(n):
        a = path[max(i - 1, 0)]
        b = path[min(i + 1, n - 1)]
        tans.append((b - a).normalized())
    ref = Vector((0, 0, 1)) if abs(tans[0].z) < 0.9 else Vector((1, 0, 0))
    nrm = (ref - tans[0] * ref.dot(tans[0])).normalized()
    rings, us = [], []
    dist = 0.0
    uv = bm.loops.layers.uv.active
    for i in range(n):
        if i > 0:
            dist += (path[i] - path[i - 1]).length
            nrm = (nrm - tans[i] * nrm.dot(tans[i])).normalized()
        bin_ = tans[i].cross(nrm)
        ring = []
        for j in range(sides):
            ang = 2 * math.pi * j / sides
            ring.append(bm.verts.new(path[i] + radii[i] * (math.cos(ang) * nrm + math.sin(ang) * bin_)))
        rings.append(ring)
        us.append(u_start + dist * u_scale)
    for i in range(n - 1):
        for j in range(sides):
            j2 = (j + 1) % sides
            f = bm.faces.new([rings[i][j], rings[i][j2], rings[i + 1][j2], rings[i + 1][j]])
            uvs = [(us[i], j / sides), (us[i], (j + 1) / sides), (us[i + 1], (j + 1) / sides), (us[i + 1], j / sides)]
            for lp, c in zip(f.loops, uvs):
                lp[uv].uv = c
    if cap_end:
        f = bm.faces.new(rings[-1][::-1])
        for lp in f.loops:
            lp[uv].uv = (us[-1], 0.5)
    if cap_start:
        f = bm.faces.new(rings[0])
        for lp in f.loops:
            lp[uv].uv = (us[0], 0.5)
    return us, rings[-1]


def tris(objs):
    total = 0
    for o in objs:
        me = o.data
        me.calc_loop_triangles()
        total += len(me.loop_triangles)
    return total


def export_fbx(objs, filename):
    """Export only `objs` as FBX for Unity (Y up, metres, no materials)."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = OUT_DIR + "\\" + filename
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        axis_forward='-Z', axis_up='Y', global_scale=1.0,
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False,
        path_mode='STRIP', embed_textures=False, bake_anim=False)
    return path


def show_only(name):
    """Preview helper: hide every other asset collection in the view layer (default scene objects stay as they are)."""
    for lc in bpy.context.view_layer.layer_collection.children:
        lc.exclude = (lc.name != name)
