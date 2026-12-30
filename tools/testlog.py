"""Turns the .trx file of `dotnet test --logger trx` into a readable record: python3 tools/testlog.py <file.trx> <out.txt>"""
import sys, re, xml.etree.ElementTree as X
sys.stdout.reconfigure(encoding='utf-8'); t = X.parse(sys.argv[1]).getroot(); ns = {'t': t.tag.split('}')[0][1:]}
rows = sorted((r.get('testName'), r.get('outcome'), r.get('duration', '')[:12]) for r in t.iterfind('.//t:UnitTestResult', ns)); tm = t.find('t:Times', ns)
version = re.search(r'<Version>(.*?)</Version>', open('Directory.Build.props').read())[1]
with open(sys.argv[2], 'w', encoding='utf-8') as f:
    f.write(f"Hollow Armistice {version} · dotnet test · začátek {tm.get('start')[:19]} · konec {tm.get('finish')[:19]}\n"); f.write(f"prošlo {sum(o == 'Passed' for _, o, _ in rows)} z {len(rows)}\n\n")
    for n, o, d in rows: f.write(f"{'OK  ' if o == 'Passed' else 'FAIL'}  {d}  {n}\n")
print(open(sys.argv[2], encoding='utf-8').read().splitlines()[1])
