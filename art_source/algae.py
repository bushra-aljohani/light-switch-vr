# Left/Right are the cell's own sides (facing forward). In Unity (front = +Z) _Left is at -X.
# Algae (Chlamydomonas-like): body + 2 flagella + separate eyespot. Front (swimming direction) = -Y in Blender.
# Flagella pivots are at their base (front of the cell) so Unity can wiggle them; eyespot pivot at its centre.
exec(open(r"C:\Users\Bushr\CS732_Final\art_source\lsb.py").read())
col = collection("Algae")

bm = new_bm()
sphere(bm, (0, 0, 0), (0.38, 0.5, 0.38), segs=24, rings=14)
body = finish(bm, "Algae_Body", col)

def flagellum(side, name):
    s = 1 if side == "L" else -1   # facing -Y in Blender, +X is the cell's LEFT
    base = (s * 0.07, -0.48, 0.0)
    ctrl = [base, (s * 0.2, -0.82, 0.12), (s * 0.45, -1.12, 0.0), (s * 0.62, -1.45, -0.14), (s * 0.55, -1.8, -0.02)]
    path = catmull(ctrl, per_seg=4)
    bm = new_bm()
    tube(bm, path, lerp_radii(path, 0.04, 0.012, 0.7), 6, 0.0, 1.0 / 1.5, cap_start=True, cap_end=True)
    return finish(bm, name, col, origin=base)

flag_l = flagellum("L", "Algae_Flagellum_Left")
flag_r = flagellum("R", "Algae_Flagellum_Right")

eye_c = (0.355, -0.2, 0.0)
bm = new_bm()
sphere(bm, eye_c, (0.035, 0.09, 0.09), segs=12, rings=8)
eye = finish(bm, "Algae_Eyespot", col, origin=eye_c)

ALGAE_OBJS = [body, flag_l, flag_r, eye]
print("Algae tris:", {o.name: tris([o]) for o in ALGAE_OBJS}, "total", tris(ALGAE_OBJS))
