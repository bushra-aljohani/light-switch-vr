# Channel: ion-channel protein as two separate halves. Named by the UNITY axis they sit on after export
# (Blender x<=0 half -> Unity +X = Channel_Half_PosX; Blender x>=0 half -> Unity -X = Channel_Half_NegX). Pore axis = Z (Unity Y).
# Both halves have their pivot at the pore centre, so Unity opens the channel by moving each half along +-X.
exec(open(r"C:\Users\Bushr\CS732_Final\art_source\lsb.py").read())
col = collection("Channel")
zs    = [-0.65, -0.5, -0.25, 0.0, 0.25, 0.5, 0.65]
outer = [0.62, 0.60, 0.50, 0.46, 0.50, 0.60, 0.62]
inner = [0.36, 0.30, 0.24, 0.20, 0.24, 0.30, 0.36]
profile = [(r, z) for r, z in zip(outer, zs)] + [(r, z) for r, z in zip(inner[::-1], zs[::-1])]
P = len(profile)
STEPS = 12

def half(theta0, name):
    bm = new_bm(); uv = bm.loops.layers.uv.active
    slices = []
    for s in range(STEPS + 1):
        th = theta0 + math.pi * s / STEPS
        slices.append([bm.verts.new((r * math.cos(th), r * math.sin(th), z)) for r, z in profile])
    for s in range(STEPS):
        for i in range(P):
            i2 = (i + 1) % P
            f = bm.faces.new([slices[s][i], slices[s + 1][i], slices[s + 1][i2], slices[s][i2]])
            for lp, c in zip(f.loops, [(s / STEPS, i / P), ((s + 1) / STEPS, i / P), ((s + 1) / STEPS, (i + 1) / P), (s / STEPS, (i + 1) / P)]):
                lp[uv].uv = c
    for sl, flip in ((slices[0], True), (slices[-1], False)):
        f = bm.faces.new(sl[::-1] if flip else sl)
        for lp in f.loops:
            lp[uv].uv = (0.5, 0.5)
    obj = finish(bm, name, col)
    for p in obj.data.polygons:            # flat shading on the cut caps, smooth on the wall
        if len(p.vertices) > 4:
            p.use_smooth = False
    return obj

CHANNEL_OBJS = [half(math.pi / 2, "Channel_Half_PosX"), half(-math.pi / 2, "Channel_Half_NegX")]
for o in CHANNEL_OBJS:
    o.location = (0, 0, 0)
print("Channel tris:", {o.name: tris([o]) for o in CHANNEL_OBJS}, "total", tris(CHANNEL_OBJS))
