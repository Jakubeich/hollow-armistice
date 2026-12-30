"""Events and objectives: compact text sources → data/world/events.json, objectives.json and tools/loc/events.tsv.

E id | flags | conditions ; conditions | cs title | cs text | en title | en text
O id | ai weight | effects ; effects | cs | en | ai rules ; ai rules | conditions
G id | tags | measure | target | arg | conditions | cs | en | icon        (an objective)
Flags: tags=CZE,GER from=1938-01-01 until=… chance=30 repeat=400 mode=historical days=7 pick=port major trig kind=… pic=…
' / ' inside a condition means OR.
"""
import glob, json, os, sys
root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
events, goals, loc, ids = [], [], [], set()
def split(s): return [x.strip().replace(' / ', ' | ') for x in s.split(';') if x.strip()]
def tag(s): return [x for x in s.split(',') if x]
for path in sorted(glob.glob(os.path.join(root, 'tools/content/events/*.ev'))):
    cur = None
    for no, line in enumerate(open(path, encoding='utf8'), 1):
        line = line.strip()
        if not line or line[0] == '#': continue
        kind, f = line[0], [x.strip() for x in line[1:].split('|')]; at = f'{os.path.basename(path)}:{no}'
        if kind == 'E':
            if len(f) != 7: sys.exit(f'{at}: E needs 7 fields, has {len(f)}')
            if f[0] in ids: sys.exit(f'{at}: duplicate {f[0]}')
            ids.add(f[0]); cur = {'id': f[0], 'options': []}
            for x in f[1].split():
                k, _, v = x.partition('=')
                if k == 'tags': cur['tags'] = tag(v)
                elif k in ('from', 'until', 'mode', 'pick', 'kind'): cur[k] = v
                elif k == 'pic': cur['picture'] = v
                elif k in ('chance', 'days'): cur[k] = int(v)
                elif k == 'repeat': cur['once'] = False; cur['cooldown'] = int(v or 365)
                elif k == 'major': cur['major'] = True
                elif k == 'trig': cur['triggered'] = True
                else: sys.exit(f'{at}: unknown flag {k}')
            if split(f[2]): cur['when'] = split(f[2])
            events.append(cur); loc += [(f'ev.{f[0]}.t', f[3], f[5]), (f'ev.{f[0]}.d', f[4], f[6])]
        elif kind == 'O':
            f += [''] * (7 - len(f)); o = {'id': f[0], 'effects': split(f[2]) or ['none'], 'ai': int(f[1])}
            if len(f) != 7 or cur is None: sys.exit(f'{at}: bad option')
            if split(f[5]): o['ai_if'] = split(f[5])
            if split(f[6]): o['when'] = split(f[6])
            cur['options'].append(o); loc.append((f'ev.{cur["id"]}.o.{f[0]}', f[3], f[4]))
        elif kind == 'G':
            f += [''] * (9 - len(f)); g = {'id': f[0], 'tags': tag(f[1]), 'measure': f[2], 'target': int(f[3].strip('%')), 'arg': f[4]}
            if f[3].endswith('%'): g['relative'] = True
            if split(f[5]): g['when'] = split(f[5])
            if f[8]: g['icon'] = f[8]
            goals.append(g); loc.append((f'goal.{f[0]}', f[6], f[7]))
        else: sys.exit(f'{at}: unknown line')
for e in events:
    if not e['options']: sys.exit(f'{e["id"]}: no options')
json.dump(events, open(os.path.join(root, 'data/world/events.json'), 'w'), ensure_ascii=False, indent=0)
json.dump(goals, open(os.path.join(root, 'data/world/objectives.json'), 'w'), ensure_ascii=False, indent=0)
with open(os.path.join(root, 'tools/loc/events.tsv'), 'w', encoding='utf8') as h:
    for k, c, e in loc: h.write(f'{k}\t{c}\t{e}\n')
print(f'{len(events)} events, {len(goals)} objectives, {len(loc)} texts')
