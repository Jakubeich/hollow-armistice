#!/usr/bin/env python3
"""Checks text keys that the client builds at run time, such as T("bf." + factor): every value of the source list needs a text."""
import glob, re, sys
keys = {l.split("\t")[0] for f in glob.glob("tools/loc/*.tsv") for l in open(f, encoding="utf-8")}
code = {f: open(f, encoding="utf-8").read() for f in glob.glob("src/**/*.cs", recursive=True) if "/obj/" not in f and "/bin/" not in f}; allcode = "\n".join(code.values())
enums = {m[1]: [x.strip().split("=")[0].strip() for x in m[2].split(",") if x.strip()] for m in re.finditer(r"enum (\w+)[^{]*\{([^}]*)\}", allcode)}
fam = {"ind.": "Ind", "good.": "Good", "bld.": "Bld", "gov.": "GovType", "treaty.": "TreatyKind", "cat.": "Cat", "wx.": "Weather", "bloc.": "Bloc", "bat.": "Bat", "airm.": "AirMission", "navm.": "NavalMission", "divm.": "DivMode", "opst.": "OpState", "ofst.": "OfferState", "mod.": "Mod"}
bad = []
for p, e in fam.items():
    if e not in enums: print("no enum", e); continue
    bad += [p + v for v in enums[e] if v not in ("Count", "None") and p + v not in keys]
bad += sorted({"bf." + m for m in re.findall(r'Factor\(b, [^;]*?"([a-z_]+)"', allcode)} | {"bf." + m for m in re.findall(r'\? "([a-z_]+)" : "[a-z_]+", [12]\)', allcode)} | {"bf." + m for m in re.findall(r': "([a-z_]+)", [12]\)', allcode)} - keys) if True else []
prefixes = set(re.findall(r'(?:T|App\.T|Msg)\("([a-z_.]+[._])" \+', allcode)); bad += [p + "*" for p in sorted(prefixes) if not any(k.startswith(p) for k in keys)]
bad = [b for b in dict.fromkeys(bad) if b not in keys]
print("\n".join(bad) if bad else "all run-time keys have texts"); sys.exit(bool(bad))
