"""Run from any directory. Requires .NET 10, Rojo 7 and optionally Luau CLI."""
import argparse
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
        run("luau","tests/run.luau")
    if not args.data_only:
        run("rojo","build","default.project.json","-o","Singularity.rbxlx")
