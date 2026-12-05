"""Standard cameras for each variant."""
import bpy, math
from mathutils import Vector, Matrix
import pp_lib as pp
import build_map as bm

def shots(key, info, only=None):
    sc = bpy.data.scenes["Mapa_"+key]; v = bm.V[key]
    h = Vector((*v["casa"],0)); R = Matrix.Rotation(math.radians(v["casa_rot"]),3,"Z")
    c = Vector((*v["clareira"],0))
    E = Vector((*info["mina"],0)); gate = Vector((*info["passagem"],0))
    od = bm.edge(v["passo"]).normalized().to_3d(); md = E.normalized()
    up = lambda z: Vector((0,0,z))
    cams = {
      "topo":     ((0,0,700), (0,0.01,0), dict(ortho=300, res=(1200,1200))),
      "geral":    ((-20,-215,150), (0,5,0), dict(lens=36, res=(1600,950))),
      "casa":     (h + R @ Vector((17,-9,3.4)), h + up(1.8), dict(lens=30, res=(1600,900))),
      "clareira": (c + Vector((7.5,-4,1.7)), c + up(0.8), dict(lens=24, res=(1600,900))),
      "mina":     (E - md*26 + Vector((-md.y,md.x,0))*4 + up(1.7), E + up(4), dict(lens=24, res=(1600,900))),
      "saida":    (gate - od*24 + up(1.7), gate + up(5), dict(lens=24, res=(1600,900))),
    }
    for n,(pos,tgt,kw) in cams.items():
        if only and n not in only: continue
        pp.shot(sc, "%s_%s.jpg" % (key,n), pos, tgt, **kw)
