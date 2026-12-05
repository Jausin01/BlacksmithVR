
"""Finds nearly coplanar faces that overlap and would flicker (z-fighting)."""
import bpy, re
import numpy as np
from collections import defaultdict

def family(name):
    return re.sub(r"(\.\d+|_\d+)+$", "", name)

def up_triangles(sc, max_z=4.0, min_up=0.97):
    tris, owners, names = [], [], []
    for o in sc.collection.all_objects:
        if o.type != "MESH": continue
        me = o.data; me.calc_loop_triangles()
        if not len(me.loop_triangles): continue
        co = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        M = np.array(o.matrix_basis, np.float64); co = co @ M[:3,:3].T + M[:3,3]
        idx = np.empty(len(me.loop_triangles)*3, np.int32); me.loop_triangles.foreach_get("vertices", idx)
        t = co[idx.reshape(-1, 3)]
        n = np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0]); ln = np.linalg.norm(n, axis=1)
        keep = (ln > 1e-5) & ((n[:,2] > min_up*ln)) & (t[:,:,2].max(axis=1) < max_z)
        if keep.any():
            tris.append(t[keep]); owners.append(np.full(int(keep.sum()), len(names))); names.append(o.name)
    return np.concatenate(tris), np.concatenate(owners), names

def clip_area(a, b):
    """area shared by two triangles seen from above"""
    def ccw(p):
        return p if (p[1][0]-p[0][0])*(p[2][1]-p[0][1]) - (p[1][1]-p[0][1])*(p[2][0]-p[0][0]) > 0 else p[::-1]
    poly, clip = ccw(a), ccw(b)
    for i in range(3):
        (x1, y1), (x2, y2) = clip[i], clip[(i+1) % 3]
        side = lambda p: (x2-x1)*(p[1]-y1) - (y2-y1)*(p[0]-x1)
        out = []
        for j, p in enumerate(poly):
            q = poly[j-1]; sp, sq = side(p), side(q)
            if (sp >= 0) != (sq >= 0):
                k = sq/(sq-sp); out.append((q[0]+(p[0]-q[0])*k, q[1]+(p[1]-q[1])*k))
            if sp >= 0: out.append(p)
        poly = out
        if len(poly) < 3: return 0.0, None
    area = abs(sum(poly[i-1][0]*p[1] - p[0]*poly[i-1][1] for i, p in enumerate(poly)))/2
    return area, (sum(p[0] for p in poly)/len(poly), sum(p[1] for p in poly)/len(poly))

def find(sc, gap=0.012, min_area=0.002, cell=1.0):
    """{(family a, family b): [area, pairs, smallest gap, largest gap, sample point]}"""
    t, own, names = up_triangles(sc)
    lo = t.min(axis=1); hi = t.max(axis=1); z = t[:,:,2].mean(axis=1)
    flat = t[:,:,:2].tolist()
    grid = defaultdict(list)
    big = []
    for i in range(len(t)):
        x0, y0 = int(lo[i,0]//cell), int(lo[i,1]//cell); x1, y1 = int(hi[i,0]//cell), int(hi[i,1]//cell)
        for x in range(x0, x1+1):
            for y in range(y0, y1+1): grid[(x, y)].append(i)
    seen, found = set(), {}
    for items in grid.values():
        if len(items) < 2: continue
        ids = np.array(items); order = ids[np.argsort(z[ids])]; zs = z[order]
        ends = np.searchsorted(zs, zs + gap + 0.03, side="right")
        for k, i in enumerate(order):
            rest = order[k+1:ends[k]]
            if not len(rest): continue
            ok = (lo[rest,0] < hi[i,0]-0.01) & (hi[rest,0] > lo[i,0]+0.01) & (lo[rest,1] < hi[i,1]-0.01) & (hi[rest,1] > lo[i,1]+0.01)
            for j in rest[ok]:
                key = (min(i, j), max(i, j))
                if key in seen: continue
                seen.add(key)
                a, b = (i, j) if own[i] <= own[j] else (j, i)
                area, mid = clip_area([tuple(p) for p in flat[a]], [tuple(p) for p in flat[b]])
                if area < min_area: continue
                # height difference of both planes inside the shared region
                def height(k):
                    n = np.cross(t[k,1]-t[k,0], t[k,2]-t[k,0])
                    return t[k,0,2] - (n[0]*(mid[0]-t[k,0,0]) + n[1]*(mid[1]-t[k,0,1]))/n[2]
                za = height(a); d = abs(za-height(b))
                c = (mid[0], mid[1], za)
                if d > gap: continue
                pair = (family(names[own[a]]), family(names[own[b]]))
                r = found.setdefault(pair, [0.0, 0, 9, 0, [round(float(v),2) for v in c]])
                r[0] += area; r[1] += 1; r[2] = min(r[2], d); r[3] = max(r[3], d)
    return found

def report(sc, top=30, **kw):
    found = find(sc, **kw)
    rows = sorted(found.items(), key=lambda kv: -kv[1][0])
    return {"total_m2": round(sum(v[0] for v in found.values()), 1),
            "rows": [[a, b, round(v[0],2), v[1], round(float(v[2]),4), round(float(v[3]),4), v[4]] for (a, b), v in rows[:top]]}
