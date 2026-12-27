"""Builds the Roblox edition. Runs from any directory. Needs .NET 10 and Rojo 7, for --test also the Luau command line.

python Roblox/build.py           translates the game from C# and builds Roblox/Singularity.rbxl
python Roblox/build.py --data    only translates, for work with "rojo serve"
python Roblox/build.py --test    also compares the rules and languages with the PC game and plays the client and the server
"""
import argparse
import re
import subprocess
import sys
import tempfile
import time
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

root = Path(__file__).resolve().parent
sys.path.insert(0, str(root / "tests"))
from stage import stage  # noqa: E402

LUAU = ["luau", "-O2", "--codegen"]
# A name, a program and its arguments. Each one is a process of its own, so they run side by side.
TESTS = [("game", part) for part in ("solo", "finish", "table", "match", "shop", "storage")]
TESTS += [("units", *a.split()) for a in ("codec 0 60", "codec 4 40", "orders", "names", "runner")]
# Width, height, start, month, seed, presses: every tab and then buttons at random.
TESTS += [("explore", *a.split()) for a in ("1600 900 0 40 5 60", "844 390 3 20 6 60", "1280 720 4 10 7 60", "844 390 0 70 8 60")]
# The same in other languages: nothing on the screen may stay in Russian.
TESTS += [("explore", *a.split()) for a in ("1600 900 2 143 3 60 en", "844 390 1 60 9 60 en", "1280 720 1 100 9 60 es", "844 390 4 30 5 60 es")]
TESTS += [("tongue",), ("launch",)]
PARITY = ["solo_0", "solo_1", "solo_2", "solo_3", "solo_4", "match", "texts"]


def run(*command, cwd=root):
    subprocess.run(command, check=True, cwd=cwd)


def translate():
    run("dotnet", "run", "--project", "../Tools/Luau", "-c", "Release", "--", "..", "generated/Rules", "generated/Screens")
    words()


def words():
    """The table of languages as modules that Studio can open."""
    folder, pieces, size = root / "generated/Words", [[]], 0
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob("*.luau"):
        old.unlink()
    for line in (root.parent / "Languages/words.tsv").read_text(encoding="utf-8").splitlines()[1:]:
        if size + len(line.encode()) > 180_000:
            pieces.append([])
            size = 0
        pieces[-1].append(line)
        size += len(line.encode()) + 1
    for i, lines in enumerate(pieces, 1):
        (folder / f"Words{i}.luau").write_text("return [==[\n" + "\n".join(lines) + "\n]==]\n", encoding="utf-8")
    (folder / "Count.luau").write_text(f"return {len(pieces)}\n", encoding="utf-8")


def own_texts():
    """Russian texts of the hand-written part as a module, a test looks for their translations."""
    found = set()
    for file in sorted((root / "src").rglob("*.luau")):
        for line in file.read_text(encoding="utf-8").splitlines():
            if not line.lstrip().startswith("--"):
                found |= {t for t in re.findall(r'"((?:[^"\\]|\\.)*)"', line) if re.search("[А-Яа-яЁё]", t)}
    return "return {\n" + "".join(f'"{t}",\n' for t in sorted(found)) + "}\n"


def undefined():
    """The translator writes calls, the hand-written part answers them. A call of something that nobody defines is an error."""
    files = [*root.glob("generated/*/*.luau"), *root.glob("src/client/*.luau"), *root.glob("src/shared/*.luau")]
    methods, helpers, calls, uses = set(), set(), {}, {}
    # Methods of Roblox itself.
    methods |= set("""CanSendGameInviteAsync CaptureFocus Connect DecompressBuffer Destroy FindFirstChild FireServer GetFocusedTextBox GetInsetArea
        GetProductInfoAsync GetPropertyChangedSignal GetService GetTextBoundsAsync IsFocused PromptGameInvite PromptGamePassPurchase
        PromptProductPurchase ReleaseFocus SendAsync SetControlPoints SetCore SetCoreGuiEnabled WaitForChild""".split())
    for file in files:
        text = file.read_text(encoding="utf-8")
        methods |= set(re.findall(r"function [\w.]+[.:](\w+)", text)) | set(re.findall(r"[.](\w+)\s*=\s*function", text))
        methods |= set(re.findall(r"[{,;]\s*(\w+)\s*=\s*function", text))
        helpers |= set(re.findall(r"\bR\.(\w+)\s*=", text)) | set(re.findall(r"function R\.(\w+)", text))
        for found in re.finditer(r":(\w+)\(", text):
            calls.setdefault(found[1], file.name)
        for found in re.finditer(r"\bR\.(\w+)", text):
            uses.setdefault(found[1], file.name)
    missing = [f"{n} in {f}" for n, f in calls.items() if n not in methods and n[0].isupper()]
    missing += [f"R.{n} in {f}" for n, f in uses.items() if n not in helpers]
    if missing:
        raise SystemExit("Nobody defines: " + ", ".join(sorted(missing)))


def compile_all():
    files = [str(f) for folder in ("src", "generated") for f in sorted((root / folder).rglob("*.luau"))]
    subprocess.run(["luau-compile", "--null", *files], stdout=subprocess.DEVNULL, check=True)
    print(f"{len(files)} files of Luau compile")


def test():
    with tempfile.TemporaryDirectory() as folder:
        game, reference = Path(folder) / "game", Path(folder) / "pc"
        stage(game)
        run("dotnet", "run", "--project", "../Tools/Parity", "-c", "Release", "--", str(reference))
        run("dotnet", "run", "--project", "../Tools/Words", "-c", "Release", "--", "..", str(game / "Told.luau"))
        (game / "Own.luau").write_text(own_texts(), encoding="utf-8")

        def play(command):
            started = time.time()
            try:
                done = subprocess.run([*LUAU, command[0] + ".luau", "-a", *command[1:]], cwd=game, capture_output=True, text=True,
                                      encoding="utf-8", timeout=900)
                return done.returncode == 0, done.stdout, done.stderr, time.time() - started
            except subprocess.TimeoutExpired:
                return False, "", "took too long", time.time() - started

        def one(command):
            good, out, err, took = play(command)
            last = (out.strip().splitlines() or [""])[-1]
            return good, f"{last} ({took:.0f} s)" if good else f"{' '.join(command)}: {out[-1500:]}\n{err[-1500:]}"

        def same(name):
            good, out, err, took = play(("parity", name))
            if not good:
                return False, f"parity {name}: {out[-500:]}\n{err[-1500:]}"
            pc, roblox = (reference / f"{name}.txt").read_text(encoding="utf-8").splitlines(), out.splitlines()
            for line, (a, b) in enumerate(zip(pc, roblox), 1):
                if a != b and not close(a, b):
                    return False, f"parity {name}, line {line}:\n  PC      {a[:400]}\n  Roblox  {b[:400]}"
            if len(pc) != len(roblox):
                return False, f"parity {name}: {len(pc)} lines on the PC, {len(roblox)} on Roblox"
            return True, f"parity {name}: {len(pc)} lines are the same ({took:.0f} s)"

        with ThreadPoolExecutor(4) as pool:
            jobs = [pool.submit(same, n) for n in PARITY] + [pool.submit(one, t) for t in TESTS]
            results = [j.result() for j in jobs]
    for good, text in results:
        print("ok  " if good else "FAIL", text)
    failed = sum(not good for good, _ in results)
    if failed:
        raise SystemExit(f"{failed} of {len(results)} tests failed")
    print(f"All {len(results)} tests passed")


def close(a, b):
    """Numbers of a month may differ in the last digits, the mathematical libraries are different ones."""
    if a[:2] != "M " or b[:2] != "M ":
        return False
    a, b = ([float(x) for x in line[2:].split()] for line in (a, b))
    return len(a) == len(b) and all(abs(x - y) <= 1e-9 * max(1, abs(x)) for x, y in zip(a, b))


def place():
    """The place as XML to look into it, then the same as a binary file for Studio and for publishing."""
    with tempfile.TemporaryDirectory() as folder:
        run("rojo", "build", "default.project.json", "-o", str(Path(folder) / "place.rbxlx"))
        tree = ET.parse(Path(folder) / "place.rbxlx").getroot()

    def find(path):
        at = tree
        for name in path.split("/"):
            at = next((i for i in at.findall("Item") if i.findtext("./Properties/string[@name='Name']") == name), None)
            if at is None:
                raise SystemExit(f"{path} is missing in the place")
        return at

    shared, player = "ReplicatedStorage/Singularity/", "StarterPlayer/StarterPlayerScripts/"
    wanted = {"ServerScriptService/Singularity/Main": "Script", player + "Singularity/Main": "LocalScript", player + "PlayerModule": "ModuleScript",
              player + "PlayerScriptsLoader": "LocalScript", player + "RbxCharacterSounds": "LocalScript"}
    for name, folder, at in (("src/server", "", "ServerScriptService/Singularity/"), ("src/shared", "", shared), ("src/client", "", player + "Singularity/"),
                             ("generated/Rules", "Rules/", shared), ("generated/Screens", "Screens/", player + "Singularity/"),
                             ("generated/Words", "Words/", player + "Singularity/")):
        for file in (root / name).glob("*.luau"):
            if "." not in file.stem:
                wanted[at + folder + file.stem] = "ModuleScript"
    for path, kind in wanted.items():
        if find(path).get("class") != kind:
            raise SystemExit(f"{path} is a {find(path).get('class')}, not a {kind}")
    if find("Players").findtext("./Properties/bool[@name='CharacterAutoLoads']") != "false":
        raise SystemExit("Characters would load")
    longest = max(len(s.text or "") for s in tree.iter() if s.get("name") == "Source")
    if longest >= 200_000:
        raise SystemExit(f"Studio does not open scripts of {longest} characters")
    run("rojo", "build", "default.project.json", "-o", "Singularity.rbxl")
    print(f"Singularity.rbxl: {len(wanted)} scripts, {(root / 'Singularity.rbxl').stat().st_size // 1000} KB")


if __name__ == "__main__":
    options = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    options.add_argument("--test", action="store_true")
    options.add_argument("--data", action="store_true")
    args = options.parse_args()
    translate()
    if args.test:
        undefined()
        compile_all()
        test()
    if not args.data:
        place()
