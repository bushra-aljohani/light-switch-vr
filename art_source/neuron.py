# Neuron: soma + dendrites + axon (3 separate meshes). Run inside Blender: exec(open(path).read()) after lsb.py.
# Axon/dendrite UV "u" = distance from the soma (normalised), so a Unity shader can run a spike along it.
exec(open(r"C:\Users\Bushr\CS732_Final\art_source\lsb.py").read())
cube = bpy.data.objects.get("Cube")
if cube:
    cube.hide_set(True); cube.hide_render = True
random.seed(7)
col = collection("Neuron")
SIDES = 8

# Soma
bm = new_bm()
sphere(bm, (0, 0, 0), (0.62, 0.55, 0.5), segs=20, rings=12)
soma = finish(bm, "Neuron_Soma", col)

# Axon: main fibre + 3 branches + end bulbs
main_ctrl = [(0.5, 0, 0), (1.6, 0.25, 0.1), (3.0, 0.9, 0.45), (4.6, 0.6, 1.1), (6.2, 1.2, 1.0), (7.6, 1.0, 0.6)]
main = catmull(main_ctrl, per_seg=5)
us_scale = 1.0 / 10.5
bm = new_bm()
us_main, _ = tube(bm, main, lerp_radii(main, 0.17, 0.07, 0.8), SIDES, 0.0, us_scale, cap_end=True)
bulbs = [(main[-1], us_main[-1])]          # (position, u at that fibre end)

def branch(idx, dirvec, length, wob):
    pts = [main[idx]]
    d = Vector(dirvec).normalized()
    for _ in range(8):
        d = (d + Vector((random.uniform(-wob, wob), random.uniform(-wob, wob), random.uniform(-wob, wob)))).normalized()
        pts.append(pts[-1] + d * (length / 8))
    path = catmull(pts, per_seg=2)
    us_b, _ = tube(bm, path, lerp_radii(path, 0.07, 0.04), SIDES, us_main[idx], us_scale, cap_end=True)
    bulbs.append((path[-1], us_b[-1]))

n = len(main)
branch(int(n * 0.55), (0.6, 0.9, 0.5), 2.0, 0.25)
branch(int(n * 0.55), (0.7, -0.7, 0.2), 1.8, 0.25)
branch(int(n * 0.78), (0.5, -0.4, 0.9), 1.6, 0.25)
uv_layer = bm.loops.layers.uv.active
for pos, u_end in bulbs:
    first = len(bm.faces)
    icosphere(bm, pos, 0.13, 1)
    bm.faces.ensure_lookup_table()
    for f in bm.faces[first:]:                 # every bulb face gets the u of its fibre end, so the spike lights it as one piece
        for lp in f.loops:
            lp[uv_layer].uv = (u_end, 0.5)
axon = finish(bm, "Neuron_Axon", col)

# Dendrites: 6 primaries on the left side, 2 sub-branches each
random.seed(11)
dirs = [(-1, 0.35, 0.45), (-1, -0.45, 0.5), (-0.65, 0.95, -0.25), (-0.8, -0.85, -0.3), (-0.3, 0.45, 1.0), (-0.3, -0.35, -1.0)]
bm = new_bm()
DS = 1.0 / 4.6
for dv in dirs:
    d = Vector(dv).normalized()
    pts = [d * 0.5]
    for _ in range(6):
        d = (d + Vector((random.uniform(-0.2, 0.2), random.uniform(-0.2, 0.2), random.uniform(-0.2, 0.2)))).normalized()
        pts.append(pts[-1] + d * 0.4)
    path = catmull(pts, per_seg=2)
    us_d, _ = tube(bm, path, lerp_radii(path, 0.22, 0.05, 0.9), SIDES, 0.0, DS, cap_end=True)
    for frac, sgn in ((0.45, 1), (0.7, -1)):
        i0 = int(len(path) * frac)
        bd = (path[i0] - path[i0 - 1]).normalized()
        axis = bd.cross(Vector((0, 0, 1)))
        if axis.length < 0.1:
            axis = Vector((1, 0, 0))
        bd = (Matrix.Rotation(sgn * 0.7, 3, axis.normalized()) @ bd).normalized()
        sp = [path[i0]]
        for _ in range(4):
            bd = (bd + Vector((random.uniform(-0.2, 0.2), random.uniform(-0.2, 0.2), random.uniform(-0.2, 0.2)))).normalized()
            sp.append(sp[-1] + bd * 0.38)
        spath = catmull(sp, per_seg=2)
        tube(bm, spath, lerp_radii(spath, 0.11, 0.035), SIDES, us_d[i0], DS, cap_end=True)
dend = finish(bm, "Neuron_Dendrites", col)

NEURON_OBJS = [soma, dend, axon]
print("Neuron tris:", {o.name: tris([o]) for o in NEURON_OBJS}, "total", tris(NEURON_OBJS))
