"""Final cleanup of Mapa_Final: bridges, track, ground, mine mouth, exit and house. Runs once per built scene."""
import fix_bridges, fix_rails, fix_ground, fix_cave, fix_exit, fix_house

def apply(sc):
    if sc.get("map_fixed"): return {"skipped": "already fixed"}
    report = {"bridges": fix_bridges.apply(sc), "rails": fix_rails.apply(sc), "ground": fix_ground.apply(sc),
              "cave": fix_cave.apply(sc), "exit": fix_exit.apply(sc), "house": fix_house.apply(sc)}
    sc["map_fixed"] = True
    return report
