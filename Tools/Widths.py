#!/usr/bin/env python3
"""Writes Roblox/src/client/Widths.luau: how wide every letter of the three faces is, in thousandths of their size.
Screens measure thousands of texts for one picture, so they add up widths instead of asking the engine. Needs fonttools.
Usage: Widths.py Roboto-Regular.ttf Roboto-Bold.ttf RobotoMono-Medium.ttf"""
import sys
from pathlib import Path
from fontTools.ttLib import TTFont

letters=[*range(32,127),*range(0xA0,0x100),*range(0x401,0x402),*range(0x410,0x450),0x451,0x2013,0x2014,0x2018,0x2019,0x201C,0x201D,0x201E,0x2022,0x2026,0x2039,0x203A,0x2116,0x2190,0x2192,0x2212,0x2248,0x2264,0x2265,0x2082,0x20AC]
out=["-- Made by Tools/Widths.py from Roboto and Roboto Mono: widths of letters in thousandths of the size.","return {"]
for name,path in zip(("sans","bold","mono"),sys.argv[1:]):
    font=TTFont(path);units=font["head"].unitsPerEm;cmap=font.getBestCmap();wide=font["hmtx"]
    parts=[f"[{c}]={round(wide[cmap[c]][0]*1000/units)}" for c in letters if c in cmap]
    print(name,"missing",[chr(c) for c in letters if c not in cmap],font["hhea"].ascent/units,font["hhea"].descent/units)
    out.append(f"\t{name}={{{','.join(parts)}}},")
Path(__file__).resolve().parent.parent.joinpath("Roblox/src/client/Widths.luau").write_text("\n".join(out)+"\n}\n",encoding="utf-8")
