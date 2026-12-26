"""Puts chosen music into the game (RSG-T325).

    python -I tools/music.py LIBRARY CHOICES.json     (CHOICES: {"slot": "path of the file in LIBRARY", ...}; "top" takes the first of each)
    python -I tools/music.py LIBRARY --suno DIR       (WAVs named after their slot, owned by MindAttic; they replace what is there)

LIBRARY holds list.json: what each candidate is, where it loops, how loud it is, who made it and on what terms. A track is cut to the
part the game plays, brought to one loudness and written to Assets/Resources/Music/<slot>.ogg; songs.json beside them tells the game
where each loops and is where the credits page reads its names. The downloads themselves stay out of the repo.
"""
import json, os, re, subprocess, sys

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(HERE, "Assets", "Resources", "Music")
LOUD = -16.0        # LUFS
ONCE = {"victory", "gameover"}


def ff(*a):
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostdin", "-y", *a], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        sys.exit(r.stderr[-600:])
    return r.stderr


def loudness(path):
    text = ff("-i", path, "-af", "ebur128=peak=true", "-f", "null", "-")
    tail = text[text.rindex("Summary:"):]
    return float(re.search(r"I:\s+(-?[\d.]+) LUFS", tail)[1]), float(re.search(r"Peak:\s+(-?[\d.]+|-inf) dBFS", tail)[1].replace("-inf", "-99"))


def length(path):
    h, m, s = re.search(r"Duration: (\d+):(\d+):([\d.]+)", subprocess.run(["ffmpeg", "-hide_banner", "-i", path], capture_output=True, text=True, errors="replace").stderr).groups()
    return int(h) * 3600 + int(m) * 60 + float(s)


def make(slot, path, t):
    long, once = length(path), slot in ONCE
    a, b = t.get("loop_start_s"), t.get("loop_end_s")
    if a is None or b is None or b - a < 60:
        a, b = 0.0, long
    good = (t.get("loop_match") or 0) >= 0.8
    fade = 0.35 if good else 4.0
    # A boss is there at once; a stage may take a few seconds to rise; a title or an ending is heard from its beginning.
    lead = max(fade, 1.0) if slot.startswith(("boss", "last")) else 0 if slot in ONCE or slot == "title" else 20.0
    start = 0.0 if once or slot == "title" else max(0.0, a - lead)
    end = min(long, start + 75.0 if once else b)
    loud, peak = loudness(path)
    gain = LOUD - loud
    chain = f"volume={gain:.2f}dB"
    if peak + gain > -1:
        chain += ",alimiter=limit=0.891:level=false"
    if once:
        chain += f",afade=t=out:st={end - start - 6:.2f}:d=6"
    os.makedirs(OUT, exist_ok=True)
    ff("-ss", f"{start:.3f}", "-t", f"{end - start:.3f}", "-i", path, "-vn", "-map_metadata", "-1", "-af", chain, "-ar", "44100", "-ac", "2",
       "-c:a", "libvorbis", "-q:a", "6", os.path.join(OUT, slot + ".ogg"))
    # The loop begins at least one fade in, so there is something to fade in from.
    loop = max(a - start, fade)
    return dict(slot=slot, title=t["title"], artist=t["artist"], licence=t["licence"], url=t.get("page_url") or "", loopStart=round(loop, 3), loopEnd=round(end - start, 3), fade=fade, once=once)


def main():
    lib = sys.argv[1]
    book = {}
    index = os.path.join(OUT, "songs.json")
    if os.path.exists(index):
        book = {s["slot"]: s for s in json.load(open(index, encoding="utf-8"))["songs"]}
    if sys.argv[2] == "--suno":
        for f in sorted(os.listdir(sys.argv[3])):
            slot, kind = os.path.splitext(f)
            if kind.lower() in (".wav", ".mp3", ".flac"):
                book[slot] = make(slot, os.path.join(sys.argv[3], f), dict(title=slot, artist="MindAttic, made with Suno", licence="MindAttic"))
                print(slot)
    else:
        rows = json.load(open(os.path.join(lib, "list.json"), encoding="utf-8"))
        want = {} if sys.argv[2] == "top" else json.load(open(sys.argv[2], encoding="utf-8"))
        if sys.argv[2] == "top":
            for r in rows:
                want.setdefault(r["slot"], r["file"])
        for slot, file in want.items():
            t = next(r for r in rows if r["file"] == file and (r["slot"] == slot or True))
            book[slot] = make(slot, os.path.join(lib, file), t)
            print(slot, "-", t["title"], flush=True)
    json.dump(dict(songs=[book[k] for k in sorted(book)]), open(index, "w", encoding="utf-8", newline="\n"), indent=1, ensure_ascii=False)


main()
