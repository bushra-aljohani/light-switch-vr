# Mouse_Stylised: separate parts so Unity can animate walk/freeze without a rig. Nose points toward -Y in Blender; feet on z=0.
# Left/Right are the animal's own sides (facing forward). In Unity (nose = +Z) the _L parts are at -X, the _R parts at +X.
# Pivots: head at the neck, ears at their base, tail at its base, feet/eyes/nose at their centres.
exec(open(r"C:\Users\Bushr\CS732_Final\art_source\lsb.py").read())
col = collection("Mouse")
parts = []

def ell(name, center, radii, segs=16, rings=10, origin=None, yaw=0.0):
    bm = new_bm()
    sphere(bm, center, radii, segs, rings)
    if yaw:
        bmesh.ops.rotate(bm, verts=bm.verts[:], cent=Vector(center), matrix=Matrix.Rotation(yaw, 3, 'Z'))
    parts.append(finish(bm, name, col, origin=origin if origin is not None else center))

ell("Mouse_Body", (0, 0.05, 0.2), (0.17, 0.27, 0.16), 24, 14)
ell("Mouse_Head", (0, -0.32, 0.2), (0.11, 0.17, 0.10), 20, 12, origin=(0, -0.2, 0.2))
ell("Mouse_Nose", (0, -0.495, 0.2), (0.028, 0.028, 0.028), 10, 6)
for s, tag in ((1, "L"), (-1, "R")):
    ell("Mouse_Eye_" + tag, (s * 0.078, -0.39, 0.255), (0.026, 0.026, 0.026), 10, 6)
    ell("Mouse_Ear_" + tag, (s * 0.115, -0.25, 0.305), (0.02, 0.085, 0.085), 14, 8, origin=(s * 0.09, -0.25, 0.26), yaw=-s * math.radians(35))
for s, tag in ((1, "L"), (-1, "R")):
    ell("Mouse_Foot_Front_" + tag, (s * 0.10, -0.13, 0.03), (0.04, 0.065, 0.03), 12, 6)
    ell("Mouse_Foot_Back_" + tag, (s * 0.11, 0.21, 0.035), (0.05, 0.085, 0.035), 12, 6)

tail_base = (0, 0.30, 0.18)
ctrl = [tail_base, (0, 0.5, 0.14), (0.08, 0.7, 0.08), (0.18, 0.88, 0.12), (0.2, 1.05, 0.22)]
path = catmull(ctrl, per_seg=4)
bm = new_bm()
tube(bm, path, lerp_radii(path, 0.035, 0.008, 0.8), 6, 0.0, 1.0 / 1.0, cap_end=True)
parts.append(finish(bm, "Mouse_Tail", col, origin=tail_base))

MOUSE_OBJS = parts
print("Mouse tris:", tris(MOUSE_OBJS), "parts:", len(MOUSE_OBJS))
