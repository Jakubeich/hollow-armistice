#!/usr/bin/env python3
"""Builds the NuGet runtime pack of this computer from the .NET SDK in .tools, so that the export needs no further download.
Other systems need the official packs Microsoft.NETCore.App.Runtime.<rid> from nuget.org."""
import json, pathlib, sys, zipfile
root = pathlib.Path(__file__).resolve().parents[2]; dn = root / ".tools/dotnet"; rid = sys.argv[1] if len(sys.argv) > 1 else "osx-arm64"
shared = sorted((dn / "shared/Microsoft.NETCore.App").iterdir())[-1]; ver = shared.name; name = f"Microsoft.NETCore.App.Runtime.{rid}"
deps = json.loads((shared / "Microsoft.NETCore.App.deps.json").read_text()); target = next(iter(deps["targets"][k] for k in deps["targets"] if deps["targets"][k])); info = next(iter(target.values()))
if rid not in deps["runtimeTarget"]["name"]: sys.exit(f"The SDK in .tools is for {deps['runtimeTarget']['name']}, not for {rid}.")
managed, native = info["runtime"], info["native"]; files, rows = [], []
for f, v in managed.items():
    n = pathlib.Path(f).name; p = f"runtimes/{rid}/lib/net10.0/{n}"; files.append((shared / n, p)); rows.append(f'  <File Type="Managed" Path="{p}" AssemblyName="{n[:-4]}" PublicKeyToken="" AssemblyVersion="{v["assemblyVersion"]}" FileVersion="{v["fileVersion"]}" />')
for f in native:
    n = pathlib.Path(f).name; src = shared / n
    if n.endswith(".dll") or not src.exists(): src = shared / n
    if not src.exists(): continue
    p = f"runtimes/{rid}/native/{n}"; files.append((src, p)); rows.append(f'  <File Type="Native" Path="{p}" FileVersion="0.0.0.0" />')
have = {p for _, p in files}
for src in [dn / f"host/fxr/{ver}/libhostfxr.dylib", shared / "libhostpolicy.dylib"]:
    p = f"runtimes/{rid}/native/{src.name}"
    if p not in have: files.append((src, p)); rows.append(f'  <File Type="Native" Path="{p}" FileVersion="0.0.0.0" />')
feed = root / ".tools/feed"; feed.mkdir(exist_ok=True); out = feed / f"{name}.{ver}.nupkg"
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr(f"{name}.nuspec", f'<?xml version="1.0" encoding="utf-8"?><package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>{name}</id><version>{ver}</version><authors>Microsoft</authors><description>Local copy made from the SDK in .tools</description><packageTypes><packageType name="DotnetPlatform" /></packageTypes></metadata></package>')
    z.writestr("[Content_Types].xml", '<?xml version="1.0" encoding="utf-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="dll" ContentType="application/octet"/><Default Extension="dylib" ContentType="application/octet"/><Default Extension="xml" ContentType="application/octet"/><Default Extension="json" ContentType="application/octet"/><Default Extension="nuspec" ContentType="application/octet"/></Types>')
    z.writestr("data/RuntimeList.xml", f'<FileList Name=".NET 10.0" TargetFrameworkIdentifier=".NETCoreApp" TargetFrameworkVersion="10.0" FrameworkName="Microsoft.NETCore.App">\n' + "\n".join(rows) + "\n</FileList>\n")
    z.writestr(f"runtimes/{rid}/lib/net10.0/Microsoft.NETCore.App.deps.json", (shared / "Microsoft.NETCore.App.deps.json").read_text())
    for src, p in files: z.write(src, p)
print(out, len(files), "files")
