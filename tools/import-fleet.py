"""Brings the licensed warships and boss parts into StarGyre (RSG-T175, RSG-T196):
    python tools/import-fleet.py [--from USC_FBX folder] [--stations SpaceStationsCreator_FBX folder] [--only fleet|parts]

They are Ebal Studios' "Ultimate Spaceships Creator", bought by the owner and already unpacked by SpaceGod.Game. The
store licence lets a game ship them but forbids passing the files on, and this repo is public: they go into the ignored
Assets/ThirdParty and must never be committed. Without them the game builds and draws polygon ships.

The parts are the loose modules the ships are made of, the five flying insects, and the modules of the same maker's
"Space Stations Creator". Kitbash.cs builds bosses out of them; docs/BOSS_PARTS.md is the catalogue.
"""
import argparse, glob, os, re, shutil
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "..", "..", "SpaceGod.Game", "Cpp", "SourceArt", "ThirdParty", "USC", "USC_FBX")
STATIONS = os.path.join(HERE, "..", "..", "SpaceGod.Game", "Cpp", "SourceArt", "ThirdParty", "SSC", "SpaceStationsCreator_FBX")
OUT = os.path.join(HERE, "..", "Assets", "ThirdParty", "Fleet", "Resources", "Fleet")
PARTS_OUT = os.path.join(HERE, "..", "Assets", "ThirdParty", "Parts", "Resources", "Parts")

# family: how many of its hulls, evenly picked; paint size. The first three are warships over 50 m long.
FAMILIES = {
    "GalacticLeopard": (16, 2048), "VoidWhale": (14, 2048), "CraizanStar": (14, 2048), "SpaceSphinx": (8, 1024),
    "AstroEagle": (10, 1024), "CosmicShark": (12, 1024), "ForceBadger": (10, 1024), "GalaxyRaptor": (12, 1024),
    "HyperFalcon": (12, 1024), "LightFox": (12, 1024), "MeteorMantis": (12, 1024), "NightAye": (5, 1024),
    "ProtonLegacy": (12, 1024), "SpaceExcalibur": (12, 1024), "StarSparrow": (14, 1024), "StriderOx": (12, 1024),
}
PAINT = {"Red": r"_Red$", "Blue": r"_Blue$", "Grey": r"_(Grey|Gray)$", "Glow": r"_Emissi(on|ve)_?1?$"}


# The nearest an insect or a station module has to the fleet's three liveries.
PART_PAINT = {"Red": (r"_Red$", r"_Brown$"), "Blue": (r"_Blue$", r"_Purple$", r"_Green$"), "Grey": (r"_Grey$", r"_Brown$", r"_Orange$", r"_Red$"),
              "Glow": (r"_Emissi(on|ve)(1|_Red)?$",)}
PLAIN = ("CraizanStar", "SpaceExcalibur")       # sets whose meshes are called just "Wing" and "Cockpit"


def main():
    a = argparse.ArgumentParser()
    a.add_argument("--from", dest="source", default=SOURCE)
    a.add_argument("--stations", default=STATIONS)
    a.add_argument("--only", choices=("fleet", "parts"))
    a = a.parse_args()
    if not os.path.isdir(a.source): raise SystemExit("no ship pack at " + os.path.abspath(a.source))
    if a.only != "parts": fleet(a.source)
    if a.only != "fleet": parts(a.source, a.stations)


def fleet(src):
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


def parts(ships, stations):
    """Each line of parts.txt: the model file, where its paint is (the ships' own paint serves their parts), and what to
    put before its mesh names to make them unlike any other set's."""
    shutil.rmtree(PARTS_OUT, ignore_errors=True)
    os.makedirs(os.path.join(PARTS_OUT, "Paint"))
    lines = []

    def take(path, paint, before=""):
        name = os.path.splitext(os.path.basename(path))[0]
        shutil.copyfile(path, os.path.join(PARTS_OUT, name + ".fbx"))
        lines.append("%s|%s|%s" % (name, paint, before))

    def coat(name, images):
        for livery, choices in PART_PAINT.items():
            hit = next((h for want in choices for h in [sorted(p for p in images if re.search(want, os.path.splitext(os.path.basename(p))[0]))] if h), None)
            if hit: Image.open(hit[0]).convert("RGB").resize((1024, 1024), Image.LANCZOS).save(os.path.join(PARTS_OUT, "Paint", name + "_" + livery + ".png"))

    for family in FAMILIES:
        for p in sorted(glob.glob(os.path.join(ships, family, "*odules.[fF][bB][xX]"))):
            two = re.search(r"_(Main|Parts)_", os.path.basename(p))
            take(p, "Fleet/%s/Paint/%s_" % (family, two.group(1) if two else "Main"), family + "_" if family in PLAIN else "")
    for p in sorted(glob.glob(os.path.join(ships, "FlyingInsects", "*.fbx"))):
        name = os.path.splitext(os.path.basename(p))[0]
        take(p, "Parts/Paint/%s_" % name)
        coat(name, glob.glob(os.path.join(ships, "FlyingInsects", "Textures", name, "*.png")))
    for p in sorted(glob.glob(os.path.join(stations, "*", "*Modules.fbx"))):
        name = os.path.basename(os.path.dirname(p))
        take(p, "Parts/Paint/%s_" % name)
        coat(name, glob.glob(os.path.join(stations, "Textures", name, "*.png")))
    with open(os.path.join(PARTS_OUT, "parts.txt"), "w", newline="\n") as f: f.write("\n".join(lines) + "\n")
    print(len(lines), "part sets")


if __name__ == "__main__": main()
