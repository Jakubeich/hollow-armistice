#!/usr/bin/env python3
"""Collects the results of complete automatic games (runner verb `full`) into a Markdown table for docs/TESTS.md."""
import glob, json, os, sys
files = sorted(glob.glob(os.path.join(sys.argv[1] if len(sys.argv) > 1 else "build/t13", "*.json")), key=lambda f: (os.path.basename(f).split("-")[0], int(os.path.basename(f)[:-5].split("-")[1])))
runs = [json.load(open(f, encoding="utf-8")) for f in files]
for sc in ("1937", "1941"):
    l = [r for r in runs if r["scenario"] == sc]
    if not l: continue
    print(f"\n### Kampaň {sc}: {len(l)} úplných průchodů\n")
    print("| Semínko | Konec | Doba běhu | Zjištěné problémy | Německo | SSSR | Japonsko | Čína | Válek | Nejdelší den | Stav na konci | Otisk |")
    print("|---|---|---|---|---|---|---|---|---|---|---|---|")
    def m(r, t):
        x = r["majors"].get(t)
        return "–" if not x else ("zanikl" if x["status"] == "gone" else ("exil" if x["status"] == "exile" else str(x["regions"])))
    for r in l:
        p = "žádné" if not r["problems"] else "; ".join(f"{q['kind']} {q['count']}×" for q in r["problems"])
        print(f"| {r['seed']} | {r['date']} | {r['seconds']/60:.0f} min | {p} | {m(r,'GER')} | {m(r,'SOV')} | {m(r,'JAP')} | {m(r,'CHI')} | {len(r['wars'])} | {r['slowest_day_s']:.1f} s | {r['years'][-1]['state_mb']:.1f} MB | `{r['hash'][:8]}` |")
    def end(r, name):
        big = [w for w in r["wars"] if w["name"] == name]
        return "–" if not big else (big[0]["end"][:7] + (" vyrovnání" if big[0]["Result"] in ("settled", "settle") else " dohoda") if big[0]["end"] else "trvá")
    print("\nPoválečné uspořádání (kraje ve vlastnictví na konci běhu; – znamená, že stát neexistuje):\n")
    T = ("GER", "GDR", "AUT", "CZE", "POL", "FRA", "VIC", "YUG", "CRO", "CHI", "MAN", "KOR", "SOV", "EST", "LAT", "LIT")
    print("| Semínko | 2. světová válka | Válka v Tichomoří | " + " | ".join(T) + " |"); print("|---" * (3 + len(T)) + "|")
    for r in l: print(f"| {r['seed']} | {end(r, '@war.ww2')} | {end(r, '@war.pacific_war')} | " + " | ".join(str(r.get("map", {}).get(t, "–")) for t in T) + " |")
    y0, y1 = [r["years"][0] for r in l], [r["years"][-1] for r in l]; avg = lambda a, k: sum(x[k] for x in a) / len(a)
    print(f"\nPrůměr prvního a posledního roku: živá paměť {avg(y0,'live_mb'):.0f} → {avg(y1,'live_mb'):.0f} MB, uložený stav {avg(y0,'state_mb'):.1f} → {avg(y1,'state_mb'):.1f} MB, průmysl světa {avg(y0,'industry'):.0f} → {avg(y1,'industry'):.0f} závodů, zásilek {avg(y0,'shipments'):.0f} → {avg(y1,'shipments'):.0f}.")
    print(f"Různých konečných stavů (otisků): {len({r['hash'] for r in l})} z {len(l)}.")
events = json.load(open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "data/world/events.json"), encoding="utf-8")) if runs and "fired" in runs[0] else []
never = [e["id"] for e in events if not any(e["id"] in r["fired"] for r in runs)]
if events: print(f"\nUdálosti, které nenastaly v žádném běhu: {len(never)} z {len(events)}" + (": " + ", ".join(never) if never else "."))
bad = {}
for r in runs:
    for q in r["problems"]: bad.setdefault(q["kind"], []).append(f"{r['scenario']}/{r['seed']} {q['count']}× {q['first']}")
print("\n" + ("Bez zjištěných problémů." if not bad else "\n".join(f"- `{k}`: " + " | ".join(v[:4]) for k, v in sorted(bad.items()))))
