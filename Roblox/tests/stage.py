"""Copies the game into a folder where the Luau command line can run it: every file gets the imitation of Roblox from Mock.luau.

python Roblox/tests/stage.py <folder>. The rules and screens have to be in Roblox/generated already (Roblox/build.py makes them).
"""
import re
import shutil
import sys
from pathlib import Path

root = Path(__file__).resolve().parent.parent
NAMES = "game,script,Instance,Enum,Vector2,UDim,UDim2,Color3,ColorSequence,Font,Path2DControlPoint,task,require,warn,workspace,os"


def stage(out: Path, generated: Path = root / "generated"):
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True)
    places = [("shared", root / "src/shared"), ("client", root / "src/client"), ("server", root / "src/server"),
              ("Rules", generated / "Rules"), ("Screens", generated / "Screens"), ("Words", generated / "Words")]
    paths = []
    for name, folder in places:
        (out / name).mkdir()
        for file in sorted(folder.glob("*.luau")):
            stem = file.name[:-5]
            text = file.read_text(encoding="utf-8")
            if name not in ("Rules", "Screens", "Words"):
                lines = text.split("\n")
                at = next(i for i, l in enumerate(lines) if not l.startswith("--"))
                lines[at] = f'local {NAMES}=require("../Mock").all("{name}/{stem}") ' + lines[at]
                text = "\n".join(lines)
                if stem.endswith((".server", ".client")):
                    text += "\nreturn true\n"
            (out / name / (stem.replace(".", "_") + ".luau")).write_text(text, encoding="utf-8")
            paths.append((name, stem))
    lines = [(root / "tests/Mock.luau").read_text(encoding="utf-8").rstrip()]
    assert lines[0].endswith("return M")
    lines[0] = lines[0][:-len("return M")]
    lines.append('local Shared=Instance.new("Folder",game:GetService("ReplicatedStorage")) Shared.Name="Singularity"')
    lines.append('local Client=Instance.new("Folder",game:GetService("StarterPlayer")) Client.Name="Singularity"')
    lines.append('local Server=Instance.new("Folder",game:GetService("ServerScriptService")) Server.Name="Singularity"')
    lines.append('local Rules=Instance.new("Folder",Shared) Rules.Name="Rules"')
    lines.append('local Screens=Instance.new("Folder",Client) Screens.Name="Screens"')
    lines.append('local Words=Instance.new("Folder",Client) Words.Name="Words"')
    parents = {"shared": "Shared", "client": "Client", "server": "Server", "Rules": "Rules", "Screens": "Screens", "Words": "Words"}
    for name, stem in paths:
        lines.append(f'M.scripts["{name}/{stem}"]=M.module({parents[name]},"{stem.split(".")[0]}","./{name}/{stem.replace(".", "_")}")')
    lines.append("return M\n")
    (out / "Mock.luau").write_text("\n".join(lines), encoding="utf-8")
    for test in (root / "tests").glob("*.luau"):
        if test.name != "Mock.luau":
            shutil.copy(test, out / test.name)


if __name__ == "__main__":
    stage(Path(sys.argv[1]), *(Path(p) for p in sys.argv[2:3]))
