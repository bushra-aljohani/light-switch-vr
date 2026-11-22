# Realistic cortical pyramidal neuron, built from a NeuroMorpho.Org reconstruction (NMO_113909, "27_den_ax").
#
# SOURCE DATA (NOT in this repository): the SWC file, downloaded by hand from https://neuromorpho.org (CC BY 4.0).
#   Set the path below, or the environment variable LS_SWC.
#   Citations: Lin_Zhang archive, PMID 30425624 / DOI 10.3389/fnana.2018.00086; NeuroMorpho.Org (RRID:SCR_002145);
#   Tecuatl C, Ljungquist B, Ascoli GA (2024) FASEB BioAdv 6(7):207-221, doi 10.1096/fba.2024-00048.
#
# SIMPLIFICATIONS (all documented in docs/DECISIONS.md D-047 to D-051):
#   - The file has NO real diameters (all neurites 0.23 um, soma 1.7 um). Thickness is designed: it tapers with the size of the
#     sub-tree and is exaggerated about 10x; the soma is enlarged.
#   - The axon is truncated: the first AXON_MAIN_UM of the main axon plus a few collaterals, each ending in a swollen terminal.
#   - Myelin sheaths are intermittent and on the main axon only (layer 2-3 axons are only partly myelinated), nodes of Ranvier are
#     exaggerated gaps, spines are placed at random on thin distal dendrites.
#   - Scale: 1 Blender unit = 50 micrometres.
# UV layers: "UVMap" u = path distance from the soma (0..1) as before; "UVMap_T" = (arrival time of the spike in seconds, glow mask),
# used by the Organic shader in arrival-time mode so the spike jumps between nodes of Ranvier.
import os, math, random
exec(open(r"C:\Users\Bushr\CS732_Final\art_source\lsb.py").read())

SWC = os.environ.get("LS_SWC", r"C:\Users\Bushr\NeuroMorpho_data\27_den_ax.CNG.swc.txt")
UM = 0.02                      # 1 micrometre in Blender units (1 unit = 50 micrometres)
AXON_MAIN_UM = 450.0           # real main-axon length kept (the real axon is much longer)
N_COLLATERALS = 4
COLLATERAL_UM = 220.0
V0 = 16.0                      # unmyelinated conduction speed in units/s (scaled for visibility)
V_MYELIN = 5.0 * V0            # myelinated parts: 5x faster
NODE_DELAY = 0.025             # s of regeneration at each node of Ranvier
# intermittent myelin on the MAIN axon only: (start, end) in micrometres of path distance from the soma
INTERNODES = [(45, 105), (113, 175), (183, 235), (300, 360), (368, 430)]
random.seed(113909)

# ---------------------------------------------------------------- read the SWC
nodes, children = {}, {}
for line in open(SWC, encoding="utf-8", errors="replace"):
    s = line.strip()
    if not s or s.startswith("#"):
        continue
    a = s.split()
    if len(a) < 7:
        continue
    i, t, p = int(a[0]), int(a[1]), int(a[6])
    nodes[i] = (t, Vector((float(a[2]), float(a[3]), float(a[4]))), float(a[5]), p)
    children.setdefault(p, []).append(i)
soma_c = nodes[1][1].copy()

seglen, dist = {}, {}
for i in sorted(nodes):
    t, pos, r, p = nodes[i]
    seglen[i] = (pos - nodes[p][1]).length if p in nodes else 0.0
    dist[i] = (dist[p] + seglen[i]) if p in nodes else 0.0
sub = {}
for i in sorted(nodes, reverse=True):
    sub[i] = seglen[i] + sum(sub[c] for c in children.get(i, []))

# ---------------------------------------------------------------- orientation: axon to +X, apical dendrite to -X and up
dend_roots = [i for i in children.get(1, []) if nodes[i][0] == 3]
apical_root = max(dend_roots, key=lambda i: sub[i])
def subtree(i):
    out, st = [], [i]
    while st:
        n = st.pop(); out.append(n); st.extend(children.get(n, []))
    return out
ap_pts = [nodes[n][1] for n in subtree(apical_root) if dist[n] < 300]
apical_dir = (sum(ap_pts, Vector()) / len(ap_pts) - soma_c).normalized()
axon_roots = [i for i in nodes if nodes[i][0] == 2 and nodes[i][3] in nodes and nodes[nodes[i][3]][0] != 2]
axon_root = max(axon_roots, key=lambda i: sub[i])
# main axon: follow the child with the biggest sub-tree
main = [axon_root]
while True:
    ch = [c for c in children.get(main[-1], []) if nodes[c][0] == 2]
    if not ch:
        break
    main.append(max(ch, key=lambda c: sub[c]))
near = next((n for n in main if dist[n] >= AXON_MAIN_UM * 0.9), main[-1])   # overall direction of the kept axon
axon_dir = (nodes[near][1] - soma_c).normalized()
X = axon_dir.copy()                                       # the kept axon runs along +X
Zup = Vector((0, 0, 1)); Z = (Zup - X * Zup.dot(X)).normalized(); Y = Z.cross(X)
R = Matrix((X, Y, Z))
tilt = Matrix.Rotation(math.radians(10), 3, 'Y')           # axon slopes gently down
def T(v):                                                   # file micrometres -> Blender units, rotated
    return (tilt @ (R @ (v - soma_c))) * UM
apical_b = (tilt @ (R @ apical_dir)).normalized()

# ---------------------------------------------------------------- helpers
def rdp(pts, eps):
    if len(pts) < 3:
        return list(range(len(pts)))
    keep = {0, len(pts) - 1}
    stack = [(0, len(pts) - 1)]
    while stack:
        a, b = stack.pop()
        ab = pts[b] - pts[a]; L = ab.length
        dmax, idx = 0.0, -1
        for k in range(a + 1, b):
            d = (pts[k] - pts[a]).length if L < 1e-9 else ((pts[k] - pts[a]).cross(ab)).length / L
            if d > dmax:
                dmax, idx = d, k
        if dmax > eps:
            keep.add(idx); stack.append((a, idx)); stack.append((idx, b))
    return sorted(keep)

def new_bm2():
    bm = bmesh.new()
    bm.loops.layers.uv.new("UVMap")
    bm.loops.layers.uv.new("UVMap_T")
    return bm

def tube2(bm, pts, radii, us, ts, masks, sides=6, cap_end=False):
    n = len(pts)
    uv0, uv1 = bm.loops.layers.uv["UVMap"], bm.loops.layers.uv["UVMap_T"]
    tans = [(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(n)]
    ref = Vector((0, 0, 1)) if abs(tans[0].z) < 0.9 else Vector((1, 0, 0))
    nrm = (ref - tans[0] * ref.dot(tans[0])).normalized()
    rings = []
    for i in range(n):
        if i > 0:
            nrm = nrm - tans[i] * nrm.dot(tans[i])
            nrm = nrm.normalized() if nrm.length > 1e-6 else Vector((0, 0, 1)).cross(tans[i]).normalized()
        bi = tans[i].cross(nrm)
        rings.append([bm.verts.new(pts[i] + radii[i] * (math.cos(2 * math.pi * j / sides) * nrm + math.sin(2 * math.pi * j / sides) * bi)) for j in range(sides)])
    for i in range(n - 1):
        for j in range(sides):
            j2 = (j + 1) % sides
            f = bm.faces.new([rings[i][j], rings[i][j2], rings[i + 1][j2], rings[i + 1][j]])
            c0 = [(us[i], j / sides), (us[i], (j + 1) / sides), (us[i + 1], (j + 1) / sides), (us[i + 1], j / sides)]
            c1 = [(ts[i], masks[i]), (ts[i], masks[i]), (ts[i + 1], masks[i + 1]), (ts[i + 1], masks[i + 1])]
            for lp, a0, a1 in zip(f.loops, c0, c1):
                lp[uv0].uv = a0; lp[uv1].uv = a1
    if cap_end:
        f = bm.faces.new(rings[-1][::-1])
        for lp in f.loops:
            lp[uv0].uv = (us[-1], 0.5); lp[uv1].uv = (ts[-1], masks[-1])

def ico_with_uv(bm, center, radius, u, t, mask=1.0, subdiv=1):
    first = len(bm.faces)
    icosphere(bm, center, radius, subdiv)
    bm.faces.ensure_lookup_table()
    uv0, uv1 = bm.loops.layers.uv["UVMap"], bm.loops.layers.uv["UVMap_T"]
    for f in bm.faces[first:]:
        for lp in f.loops:
            lp[uv0].uv = (u, 0.5); lp[uv1].uv = (t, mask)

# ---------------------------------------------------------------- dendrites
dend_set = {i for i in nodes if nodes[i][0] == 3}
def segments(root, allowed):
    """Split a tree into polylines (lists of node ids) between branch points and tips."""
    out, stack = [], [(root, None)]
    while stack:
        start, parent = stack.pop()
        seg = [start]
        while True:
            ch = [c for c in children.get(seg[-1], []) if c in allowed]
            if len(ch) == 1:
                seg.append(ch[0]); continue
            for c in ch:
                stack.append((c, seg[-1]))
            break
        out.append((parent, seg))
    return out

dmax_total = max(sub[i] for i in dend_roots)
max_dend_dist = max(dist[i] for i in dend_set)
def dend_radius(n):
    return 0.030 + (0.175 - 0.030) * (sub[n] / dmax_total) ** 0.45

bm = new_bm2()
dend_points = []                                           # (position, tangent, radius, distance) for spine placement
for root in dend_roots:
    for parent, seg in segments(root, dend_set):
        ids = seg if parent is None else [parent] + seg
        P = [T(nodes[n][1]) for n in ids]
        if parent is None:
            P = [Vector((0, 0, 0))] + P                    # start inside the soma
            ids = [1] + ids
        keep = rdp(P, 0.025)
        P2 = [P[k] for k in keep]; I2 = [ids[k] for k in keep]
        rad = [dend_radius(n) if n != 1 else dend_radius(ids[1]) for n in I2]
        us = [dist[n] / max_dend_dist for n in I2]
        sides = 8 if rad[0] > 0.10 else 6
        tube2(bm, P2, rad, us, [0.0] * len(P2), [1.0] * len(P2), sides, cap_end=True)
        for k in range(1, len(P2) - 1):
            dend_points.append((P2[k], (P2[k + 1] - P2[k - 1]).normalized(), rad[k], dist[I2[k]]))
coll = collection("NeuronPyramidal")
dendrites = finish(bm, "NeuronPyr_Dendrites", coll)

# ---------------------------------------------------------------- spines (random, on thin distal dendrites)
bm = new_bm2()
uv0, uv1 = bm.loops.layers.uv["UVMap"], bm.loops.layers.uv["UVMap_T"]
cand = [d for d in dend_points if d[2] < 0.075 and d[3] > 40]
random.shuffle(cand)
for pos, tan, r, d in cand[:150]:
    side = tan.cross(Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1)))).normalized()
    if side.length < 0.5:
        continue
    L = random.uniform(0.07, 0.115)
    base = pos + side * r * 0.8
    neck = base + side * L * 0.8
    tube2(bm, [base, base + side * L * 0.45, neck], [0.014, 0.010, 0.009], [d / max_dend_dist] * 3, [0.0] * 3, [1.0] * 3, 5)
    ico_with_uv(bm, neck + side * 0.018, 0.026, d / max_dend_dist, 0.0, 1.0, 0)
spines = finish(bm, "NeuronPyr_Spines", coll)

# ---------------------------------------------------------------- axon: truncated main axon + collaterals
axon_set = {i for i in nodes if nodes[i][0] == 2}
main_kept = [n for n in main if dist[n] - dist[axon_root] <= AXON_MAIN_UM]
d0 = dist[axon_root]
def s_of(n):                                               # micrometres along the axon from the soma
    return dist[n]
# collateral branch points on the kept main axon
cands = []
for n in main_kept[1:]:
    side = [c for c in children.get(n, []) if c in axon_set and c != (main[main.index(n) + 1] if main.index(n) + 1 < len(main) else None)]
    for c in side:
        if 45 <= dist[n] - d0 <= AXON_MAIN_UM - 40:
            cands.append((sub[c], n, c))
cands.sort(reverse=True)
chosen = []
for subl, n, c in cands:
    if all(abs(dist[n] - dist[m]) > 55 for _, m, _ in chosen):
        chosen.append((subl, n, c))
    if len(chosen) >= N_COLLATERALS:
        break
def longest_path(start, limit_um):
    path = [start]; base = dist[start]
    while True:
        ch = [c for c in children.get(path[-1], []) if c in axon_set]
        if not ch:
            break
        nxt = max(ch, key=lambda c: sub[c])
        if dist[nxt] - base > limit_um:
            break
        path.append(nxt)
    return path

# arrival time along the main axon (piecewise: unmyelinated v0, myelinated v_myelin, node delay)
def t_main(s_um):
    t, pos = 0.0, 0.0
    for a, b in INTERNODES:
        if s_um <= a:
            return t + (s_um - pos) * UM / V0
        t += (a - pos) * UM / V0
        if s_um <= b:
            return t + (s_um - a) * UM / V_MYELIN
        t += (b - a) * UM / V_MYELIN + NODE_DELAY
        pos = b
    return t + (s_um - pos) * UM / V0
def mask_main(s_um):
    for a, b in INTERNODES:
        if a + 5 <= s_um <= b - 5:
            return 0.22                                    # core hidden under the sheath
        if a <= s_um < a + 5: return 1.0 - 0.78 * (s_um - a) / 5.0
        if b - 5 < s_um <= b: return 0.22 + 0.78 * (s_um - (b - 5)) / 5.0
    return 1.0

bm = new_bm2(); bt = new_bm2()                              # axon, terminals
paths = []                                                  # (kind, ids, t_start, s_start)
main_ids = main_kept
paths.append(("main", main_ids))
for subl, n, c in chosen:
    col = longest_path(c, COLLATERAL_UM)
    paths.append(("col", [n] + col))
    # one short side branch on this collateral
    best = None
    for m in col[2:-2]:
        for c2 in children.get(m, []):
            if c2 in axon_set and c2 not in col and (best is None or sub[c2] > best[0]):
                best = (sub[c2], m, c2)
    if best:
        side = longest_path(best[2], 90.0)
        paths.append(("side", [best[1]] + side))
all_s = [dist[n] for k, ids in paths for n in ids]
S_MAX = max(all_s)
def t_of(kind, n, ids):
    """Arrival time on an unmyelinated collateral or side branch: the parent's time plus distance / v0."""
    s_branch = dist[ids[0]]
    t0 = t_main(s_branch) if ids[0] in main_ids else t_branch[ids[0]]
    return t0 + (dist[n] - s_branch) * UM / V0
t_branch = {}
tip_data = []
for kind, ids in paths:
    P = [Vector((0, 0, 0))] + [T(nodes[n][1]) for n in ids] if kind == "main" else [T(nodes[n][1]) for n in ids]
    ids2 = [1] + ids if kind == "main" else ids
    for n in ids:                                          # arrival time of EVERY original node (side branches may start at a node that simplification drops)
        t_branch[n] = t_main(dist[n]) if kind == 'main' else t_of(kind, n, ids)
    keep = rdp(P, 0.02)
    P2 = [P[k] for k in keep]; I2 = [ids2[k] for k in keep]
    ts, ms, us, rad = [], [], [], []
    for k, n in enumerate(I2):
        s = dist[n] if n != 1 else 0.0
        if kind == "main":
            t = t_main(s); m = mask_main(s)
            r = (0.046 - 0.012 * min(1.0, s / 45.0)) if s < AXON_MAIN_UM - 50 else 0.034 - 0.022 * ((s - (AXON_MAIN_UM - 50)) / 50.0)
            r = max(r, 0.012)
        else:
            t = t_of(kind, n, ids); m = 1.0
            r = 0.024 if kind == "col" else 0.018
            r = max(0.014, r * (1.0 - 0.35 * ((s - dist[ids[0]]) / COLLATERAL_UM)))
        ts.append(t); ms.append(m); us.append(s / S_MAX); rad.append(r)
    tube2(bm, P2, rad, us, ts, ms, 6, cap_end=(kind != "main"))
    if kind != "main":
        ico_with_uv(bt, P2[-1], 0.07 if kind == "col" else 0.058, us[-1], ts[-1], 1.0, 1)
        tip_data.append(ts[-1])
axon = finish(bm, "NeuronPyr_Axon", coll)
terminals = finish(bt, "NeuronPyr_Terminals", coll)

# ---------------------------------------------------------------- myelin sheaths on the main axon only
mpts = [Vector((0, 0, 0))] + [T(nodes[n][1]) for n in main_ids]
mdist = [0.0] + [dist[n] for n in main_ids]                # micrometres
def at(s_um):
    for k in range(1, len(mdist)):
        if mdist[k] >= s_um:
            f = (s_um - mdist[k - 1]) / max(mdist[k] - mdist[k - 1], 1e-6)
            return mpts[k - 1].lerp(mpts[k], f)
    return mpts[-1]
bm = new_bm2()
for a, b in INTERNODES:
    if b > AXON_MAIN_UM:
        continue
    steps = max(8, int((b - a) / 5))
    P, rad, us, ts, ms = [], [], [], [], []
    for k in range(steps + 1):
        s = a + (b - a) * k / steps
        edge = min(k, steps - k) / max(1, steps * 0.14)
        P.append(at(s)); rad.append(0.052 + 0.040 * min(1.0, edge) ** 0.6)
        us.append(s / S_MAX); ts.append(t_main(s)); ms.append(1.0)
    tube2(bm, P, rad, us, ts, ms, 10, cap_end=False)
myelin = finish(bm, "NeuronPyr_Myelin", coll)

# ---------------------------------------------------------------- soma and nucleus
q = Vector((0, 0, 1)).rotation_difference(apical_b)
bm = new_bm2()
sphere(bm, (0, 0, 0), (0.32, 0.32, 0.50), segs=24, rings=16)
bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=q.to_matrix())
soma = finish(bm, "NeuronPyr_Soma", coll)
bm = new_bm2()
sphere(bm, (0, 0, 0), (0.17, 0.17, 0.17), segs=16, rings=10)
bmesh.ops.translate(bm, verts=bm.verts[:], vec=apical_b * -0.02)
nucleus = finish(bm, "NeuronPyr_Nucleus", coll)

PARTS = [soma, nucleus, dendrites, spines, axon, terminals, myelin]
print("PARTS tris:", {o.name: tris([o]) for o in PARTS}, "TOTAL", tris(PARTS))
print("dendrite roots:", len(dend_roots), "| collaterals:", len(chosen), "| paths:", len(paths), "| terminals:", len(tip_data))
print("axon kept main path um: %.0f | S_MAX um: %.0f | arrival time at main end: %.2f s | max terminal time: %.2f s" % (dist[main_ids[-1]] - d0, S_MAX, t_main(dist[main_ids[-1]]), max(tip_data) if tip_data else 0))
bb_min = Vector((1e9,) * 3); bb_max = Vector((-1e9,) * 3)
for o in PARTS:
    for v in o.data.vertices:
        for k in range(3):
            bb_min[k] = min(bb_min[k], v.co[k]); bb_max[k] = max(bb_max[k], v.co[k])
print("bbox units: x %.2f..%.2f  y %.2f..%.2f  z %.2f..%.2f" % (bb_min.x, bb_max.x, bb_min.y, bb_max.y, bb_min.z, bb_max.z))
NEURON_PARTS = PARTS
