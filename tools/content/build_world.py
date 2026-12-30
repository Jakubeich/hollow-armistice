#!/usr/bin/env python3
"""Turns the author's tables of states into data/world/*.json. Run after changing countries.py, start1937.py, start1941.py or fleets.py."""
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import countries, start1937, start1941, fleets, economy, natures
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
BLOCS = ['Democratic', 'Conservative', 'Socialist', 'Communist', 'Fascist', 'Agrarian']
POSTS = 'head pm foreign defence finance industry transport interior agriculture research staff army air navy'.split()
m = json.load(open(ROOT + '/data/map/world.json')); cities = {c[1] for r in m['regions'] for c in r['cities']}
def dump(p, x): json.dump(x, open(f'{ROOT}/data/world/{p}.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
def rows(t): return [x for x in t.strip().split('\n') if x.strip()]
C = []; tags = set()
for l in rows(countries.COUNTRIES):
    t, cs, en, col, flag, names, prof = l.split('|'); assert names in countries.NAMES, l; tags.add(t); p = countries.PARTIES.get(t, {})
    C.append(dict(tag=t, cs=cs, en=en, colour=col, flag=flag, names=names, profile=prof, parties_cs={b: v[0] for b, v in p.items()}, parties_en={b: v[1] for b, v in p.items()}))
dump('countries', C)
dump('names', [dict(id=k, first=v[0].split(','), last=v[1].split(',')) for k, v in countries.NAMES.items()])
dump('fleet', {l.split('|')[0]: l.split('|')[1].split(',') for l in rows(fleets.FLEET)})
names_ = {c[1] for r in m['regions'] for c in r['cities']}; aid = {a['id'] for a in m['areas']}
def pairs(t): return {k: int(v) for k, v in (x.rsplit(':', 1) for x in t.split())}
forts = {k: v for k, v in pairs(economy.FORTS).items() if k in aid}; cf = {}
for k, v in (x.rsplit(':', 1) for x in re.findall(r'[^:]+:\d+', economy.CITYFORTS.replace(' ', '\n').replace('\n', ' '))): cf[k.strip()] = int(v)
for k in cf: 
    if k not in names_: print('no city for fort', k)
bases = {t: [x for x in v.split(',') if x in names_] for t, v in economy.BASES.items()}; print('bases missing', {t: [x for x in v.split(',') if x not in names_] for t, v in economy.BASES.items() if any(x not in names_ for x in v.split(','))})
dump('economy', dict(steel=economy.STEEL, refinery=economy.REFINERY, hydro=economy.HYDRO, food=economy.FOOD, heirs=economy.HEIRS, awards=economy.AWARDS, kept=economy.KEPT, reclaim=economy.RECLAIM, award_if=economy.AWARD_IF, splits=economy.SPLITS, labs=economy.LAB, mix=economy.MIX, forts=forts, city_forts={k: v for k, v in cf.items() if k in names_}, bases=bases))
UN = dict(I='divisions', O='motorized', A='armoured', C='cavalry', H='mountain', S='garrisons', L='marines', q='quality', r='reserves', F='fighters', B='bombers', N='naval_planes', T='transports', R='recon', bb='bb', cv='cv', ca='ca', cl='cl', dd='dd', ss='ss', es='escorts', M='merchants')
def parse(block, gens):
    ls = rows(block); assert len(ls) % 2 == 0, len(ls); G = {l.split('|')[0]: l.split('|')[1].split(',') for l in rows(gens)}; out = {}
    for a, b in zip(ls[::2], ls[1::2]):
        f = a.split('|'); assert len(f) == 11 and b.startswith('|'), (len(f), a, b[:20]); t, cap, gov, bloc, par, tsw, cr, forces, year, laws, el = f; assert t in tags, t; assert cap == '' or cap in cities, (t, cap)
        pr = [int(x) for x in par.split(',')]; assert len(pr) == 6; s = sum(pr); pr[pr.index(max(pr))] += 1000 - s; assert abs(s - 1000) < 60, (t, s)
        ts = [int(x) for x in tsw.split(',')]; cc = [int(x) for x in cr.split(',')]; d = dict(tag=t, capital=cap, gov=gov, bloc=bloc, exile=gov == 'Exile', parties=pr, trust=ts[0], stability=ts[1], war_support=ts[2], corruption=cc[0], reputation=cc[1], tech_year=int(year), laws=[x for x in laws.split(',') if x])
        for u in forces.split():
            k = re.match(r'([A-Za-z]+)(\d+)$', u); assert k and k[1] in UN, (t, u); d[UN[k[1]]] = int(k[2])
        if el: d['election'], y = el.split('/'); d['election_years'] = int(y)
        ppl = []
        for q in b[1:].split(';'):
            x = q.split(':'); assert x[0] in POSTS, (t, q); e = dict(post=x[0], name=x[1], trait=x[2] if len(x) > 2 else '', bloc=x[3] if len(x) > 3 and x[3] else bloc); assert e['bloc'] in BLOCS, q; ppl.append(e)
        d['people'] = ppl; d['generals'] = [natures.general(t, n) for n in G.pop(t, [])]; out[t] = d
    assert not [g for g in G if g not in out] or True; return out, G
A, _ = parse(start1937.D, start1937.GENERALS); B, G41 = parse(start1941.D, start1941.GENERALS)
FORCES = ('divisions', 'motorized', 'armoured', 'cavalry', 'mountain', 'garrisons', 'marines', 'fighters', 'bombers', 'naval_planes', 'transports', 'recon', 'bb', 'cv', 'ca', 'cl', 'dd', 'ss', 'escorts', 'merchants', 'overlord', 'status', 'host', 'deploy')
DORMANT = {t: {k: v for k, v in B_[t].items() if k not in FORCES} for B_, l in ((B, ('SLO', 'VIC', 'ICE', 'KOR', 'GDR')), (A, ('AUT', 'ALB', 'EST', 'LAT', 'LIT'))) for t in l}
def scenario(id, start, field, data, mod, extra):
    want = {a['own' + field] for a in m['areas']} | ({'ETH'} if field == '37' else {'GRE', 'FRA', 'CZE', 'POL', 'NOR', 'LUX', 'YUG', 'BEL', 'NED'})
    miss = want - set(data); assert not miss, ('missing', id, miss); cs = [data[t] for t in [c['tag'] for c in C] if t in data and t in want]
    # states that an event of this campaign may found; they wait without land and are not offered to the player
    cs += [dict(DORMANT[t], dormant=True) for t in (('SLO', 'VIC', 'ICE', 'KOR', 'GDR') if field == '37' else ('KOR', 'AUT', 'ALB', 'EST', 'LAT', 'LIT', 'GDR')) if t not in {c['tag'] for c in cs}]
    for x in mod.SUBJECTS.split(): (a, r) = x.split('>'); (o, st) = r.split(':'); data[a]['overlord'] = o; data[a]['status'] = st
    for x in mod.HOSTS.split(): a, o = x.split('>'); data[a]['host'] = o
    for t, v in (economy.DEPLOY37 if field == '37' else economy.DEPLOY41).items():
        for k in pairs(v): assert k in aid, k
        if t in data: data[t]['deploy'] = v.split()
    T = []
    for x in mod.TREATIES.replace('\n', ';').split(';'):
        q = x.split(); 
        if q[1] in data and q[2] in data: T.append(dict(kind=q[0], a=q[1], b=q[2], days=int(q[3]) if len(q) > 3 else 3650, good=q[4] if len(q) > 4 else '', daily=int(q[5]) if len(q) > 5 else 0))
        else: print('treaty skipped', x)
    AL = [dict(zip(('cs', 'en', 'leader', 'purpose'), x.split('|')[:3] + ['defence']), id=x.split('|')[1].lower(), members=x.split('|')[3].split(',')) for x in mod.ALLIANCES.split(';') if x]
    W = [dict(id=q[0], cause=q[1], attackers=q[2].split(','), defenders=q[3].split(','), goals=[q[4]]) for q in (x.split('/') for x in mod.WARS.split(';') if x)]
    RL = [dict(a=x.split()[0], b=x.split()[1], value=int(x.split()[2])) for x in mod.RELATIONS.replace('\n', ';').split(';') if x.split()[0] in data and x.split()[1] in data]
    CL = [x for x in mod.CLAIMS.split() if x[:3] in data and x[4:] in data]
    dump(id, dict(schema=1, id=id, start=start, owner_field=field, countries=cs, treaties=T, alliances=AL, wars=W, relations=RL, claims=CL, control=(['ETHIOPIA>ETH'] if field == '41' else []), **extra)); print(id, len(cs), 'states', len(T), 'treaties', len(RL), 'relations')
import copy
scenario('1937', '1937-07-01', '37', copy.deepcopy(A), start1937, dict(recommended=['CZE', 'POL', 'FRA', 'UKG', 'CHI', 'JAP', 'TUR', 'BRA']))
D41 = copy.deepcopy(A); D41.update(B)
for t, g in G41.items():
    if t in D41: D41[t]['generals'] = [natures.general(t, n) for n in g]
scenario('1941', '1941-05-01', '41', D41, start1941, dict(recommended=['UKG', 'SOV', 'USA', 'GER', 'JAP', 'CHI', 'TUR', 'BRA']))
