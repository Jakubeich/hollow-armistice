#!/usr/bin/env python3
"""Turns tools/loc/*.tsv (key<TAB>cs<TAB>en) into data/localization/{cs,en}/*.json and reports mistakes."""
import json, glob, os, sys, re
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
bad = 0
for f in sorted(glob.glob(root + '/tools/loc/*.tsv')):
    name = os.path.basename(f)[:-4]; cs = {}; en = {}
    for n, line in enumerate(open(f, encoding='utf-8'), 1):
        line = line.rstrip('\n')
        if not line or line.startswith('#'): continue
        p = line.split('\t')
        if len(p) != 3: print(f'{name}:{n}: expected 3 columns, got {len(p)}: {line[:60]}'); bad += 1; continue
        k, a, b = p
        if k in cs: print(f'{name}:{n}: duplicate {k}'); bad += 1
        if set(re.findall(r'\{\d\}', a)) != set(re.findall(r'\{\d\}', b)): print(f'{name}:{n}: placeholders differ in {k}'); bad += 1
        cs[k] = a.replace('\\n', '\n'); en[k] = b.replace('\\n', '\n')
    for l, t in (('cs', cs), ('en', en)):
        json.dump(t, open(f'{root}/data/localization/{l}/{name}.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
sys.exit(1 if bad else 0)
