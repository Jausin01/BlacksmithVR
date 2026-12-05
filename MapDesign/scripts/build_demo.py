import json, os, sys
import pp_lib as pp
d = json.load(open(os.path.join(pp.OUT, "demo_layout.json")))
sc = pp.new_scene("Demo_Referencia")
miss = 0
for name, m in d["items"]:
    if pp.put(sc, name, matrix=pp.from_unity(m)) is None: miss += 1
pp.setup_sky(sc)
for typ, p, col in d["lights"]:
    if typ == 2: pp.light(sc, "POINT", (-p[0], -p[2], p[1]), col, 60)
