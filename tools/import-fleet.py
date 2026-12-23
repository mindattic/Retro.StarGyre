"""Brings the licensed warships into StarGyre (RSG-T175): python tools/import-fleet.py [--from USC_FBX folder]

They are Ebal Studios' "Ultimate Spaceships Creator", bought by the owner and already unpacked by SpaceGod.Game. The
store licence lets a game ship them but forbids passing the files on, and this repo is public: they go into the ignored
Assets/ThirdParty and must never be committed. Without them the game builds and draws polygon ships.
"""
import argparse, glob, os, re, shutil
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "..", "..", "SpaceGod.Game", "Cpp", "SourceArt", "ThirdParty", "USC", "USC_FBX")
OUT = os.path.join(HERE, "..", "Assets", "ThirdParty", "Fleet", "Resources", "Fleet")

# family: how many of its hulls, evenly picked; paint size. The first three are warships over 50 m long.
FAMILIES = {
    "GalacticLeopard": (16, 2048), "VoidWhale": (14, 2048), "CraizanStar": (14, 2048), "SpaceSphinx": (8, 1024),
    "AstroEagle": (10, 1024), "CosmicShark": (12, 1024), "ForceBadger": (10, 1024), "GalaxyRaptor": (12, 1024),
    "HyperFalcon": (12, 1024), "LightFox": (12, 1024), "MeteorMantis": (12, 1024), "NightAye": (5, 1024),
    "ProtonLegacy": (12, 1024), "SpaceExcalibur": (12, 1024), "StarSparrow": (14, 1024), "StriderOx": (12, 1024),
}
PAINT = {"Red": r"_Red$", "Blue": r"_Blue$", "Grey": r"_(Grey|Gray)$", "Glow": r"_Emissi(on|ve)_?1?$"}


def main():
    a = argparse.ArgumentParser()
    a.add_argument("--from", dest="source", default=SOURCE)
    src = a.parse_args().source
    if not os.path.isdir(src): raise SystemExit("no ship pack at " + os.path.abspath(src))
    shutil.rmtree(OUT, ignore_errors=True)
    lines, ships = [], 0
    for family, (count, size) in FAMILIES.items():
        num = lambda p: int(re.findall(r"(\d+)\.\w+$", p)[-1])
        hulls = sorted((p for p in glob.glob(os.path.join(src, family, "*.[fF][bB][xX]")) if "odules" not in p), key=num)
        hulls = [hulls[round(i * (len(hulls) - 1) / max(1, count - 1))] for i in range(min(count, len(hulls)))]
        to = os.path.join(OUT, family)
        os.makedirs(os.path.join(to, "Paint"))
        names = []
        for p in hulls:
            names.append(os.path.splitext(os.path.basename(p))[0])
            shutil.copyfile(p, os.path.join(to, names[-1] + ".fbx"))
        images = [p for p in glob.glob(os.path.join(src, family, "Textures", "**", "*.png"), recursive=True)
                  if not re.search(r"[\\/](Masks|Alien)[\\/]", p)]
        parts = ("Main", "Parts") if any("_Parts_" in p for p in images) else ("Main",)
        for part in parts:
            mine = [p for p in images if len(parts) == 1 or "_%s_" % part in p]
            for name, want in PAINT.items():
                hit = sorted(p for p in mine if re.search(want, os.path.splitext(os.path.basename(p))[0]))
                if not hit: print("  no", name, "for", family, part); continue
                Image.open(hit[0]).convert("RGB").resize((size, size), Image.LANCZOS).save(os.path.join(to, "Paint", part + "_" + name + ".png"))
        lines.append(family + ":" + ",".join(names)); ships += len(names)
        print(family, len(names))
    with open(os.path.join(OUT, "fleet.txt"), "w", newline="\n") as f: f.write("\n".join(lines) + "\n")
    print(ships, "ships in", len(lines), "families")


if __name__ == "__main__": main()
