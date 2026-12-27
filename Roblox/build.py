"""Run from any directory. Requires .NET 10, Rojo 7 and optionally Luau CLI."""
import argparse
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parent
def run(*cmd):
    subprocess.run(cmd, check=True, cwd=root)

if __name__ == "__main__":
    options = argparse.ArgumentParser()
    options.add_argument("--test", action="store_true")
    options.add_argument("--data-only", action="store_true")
    args = options.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        run("dotnet","run","--project","../Tools/ExportRules","-c","Release","--",tmp)
        for file in Path(tmp).glob("*.luau"):
            dest = root / ("tests" if file.stem == "Reference" else "generated")
            dest.mkdir(exist_ok=True)
            (dest / file.name).write_bytes(file.read_bytes())
    if args.test:
        for path in sorted((root / "src").rglob("*.luau")):
            subprocess.run(["luau-compile",str(path)],stdout=subprocess.DEVNULL,check=True)
        # Report drift both ways. A new desktop command needs an explicit porting decision.
        coverage = json.loads((root / "tests/commands.json").read_text())
        declared = coverage["adapted"] + coverage["deferred"]
        source_cs = (root.parent / "Domain/Orders.cs").read_text(encoding="utf-8").split("static readonly Dictionary")[0]
        desktop = re.findall(r"nameof\(World\.(\w+)\)",source_cs)
        native = "\n".join((root / "src/server" / name).read_text(encoding="utf-8")
                           for name in ("Campaign.luau","Workshop.luau","Sites.luau","Rivalry.luau","Pacts.luau"))
        handled = re.findall(r'op=="(\w+)"',native)
        if sorted(desktop)!=sorted(declared) or sorted(set(handled))!=sorted(coverage["adapted"]):
            raise SystemExit("Update tests/commands.json and verify the corresponding server handler")
        print(f"Commands: {len(set(handled))} adapted, {len(coverage['deferred'])} pending",flush=True)
        run("luau","tests/run.luau")
        # Bundle entry points with test services in a temporary script, outside the place.
        template = (root / "tests/smoke.luau").read_text(encoding="utf-8")
        def source(p):
            return (root / "src" / (p + ".luau")).read_text(encoding="utf-8")
        modules = "\n".join(
            f"script.Parent.{p.split('/')[-1]}=(function()\n{source(p)}\nend)()"
            for p in ["server/Config","server/Workshop","server/Sites","server/Rivalry","server/Pacts","server/Campaign","server/Supporter","server/Saves","client/View","client/WorkshopView","client/Operations"]
        )
        script = template.replace("-- MODULES",modules).replace("-- SERVER",source("server/Main.server")).replace("-- CLIENT",source("client/Main.client"))
        with tempfile.NamedTemporaryFile(dir=root / "tests",suffix=".luau",delete=False) as t:
            smoke = Path(t.name)
        try:
            for w,h in [(390,844),(1440,800)]:
                smoke.write_text(f"local WIDTH,HEIGHT={w},{h}\n"+script,encoding="utf-8")
                run("luau",str(smoke))
        finally:
            smoke.unlink()
    if not args.data_only:
        run("rojo","build","default.project.json","-o","Singularity.rbxlx")
        xml = ET.parse(root / "Singularity.rbxlx")
        def verify(path,kind):
            parent = xml.getroot()
            for name in path.split("/"):
                parent = next((node for node in parent.findall("Item")
                               if node.findtext("./Properties/string[@name='Name']")==name),None)
                if parent is None:
                    raise RuntimeError(f"Missing {name} in {path}")
            if parent.get("class")!=kind:
                raise RuntimeError(f"Unexpected class for {path}")
        verify("ServerScriptService/Singularity/Main","Script")
        verify("StarterPlayer/StarterPlayerScripts/Singularity/Main","LocalScript")
        for module in ("Model","Market","Data/Catalog","Data/Settings","Data/Research"):
            verify("ReplicatedStorage/Singularity/"+module,"ModuleScript")
