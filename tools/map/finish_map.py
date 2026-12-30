#!/usr/bin/env python3
"""Second stage: turns the raster result into data/map/world.json (regions, sectors, sea zones, links)."""
import json, math, os, pickle, sys, collections
import numpy as np
from PIL import Image, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); sys.path.insert(0, HERE)
from names import NAMES
from deposits import DEPOSITS
s = pickle.load(open(ROOT + '/.cache/map_stage.pkl', 'rb')); z = np.load(ROOT + '/.cache/map_stage.npz'); L = np.load(ROOT + '/.cache/label.npy', mmap_mode='r')
river = np.load(ROOT + '/.cache/river.npy', mmap_mode='r'); des = np.load(ROOT + '/.cache/des.npy'); wet = np.load(ROOT + '/.cache/wet.npy')
N, W, H, PPD, YT = s['N'], s['W'], s['H'], s['PPD'], s['YT']; reg = z['region_of']; km = z['km']; cen = z['cen']; hgt = z['hgt'] / 1000.0; l4 = z['label4']
regions, areas, seas, cities, adj = s['regions'], s['areas'], s['seas'], s['cities'], s['adj']
def unmil(y): return math.degrees((math.atan(math.exp(math.radians(y) / 1.25)) - math.pi / 4) / 0.4)
def mil(lat): return 1.25 * math.log(math.tan(math.pi / 4 + 0.4 * math.radians(lat))) * 180 / math.pi
def px(lon, lat): return int(((lon + 168.6) % 360) * PPD) % W, int((YT - mil(lat)) * PPD)
def lat_of(y): return unmil(YT - y / PPD)
def gc(a, b):  # km between two pixels
    la, lb = math.radians(lat_of(a[1])), math.radians(lat_of(b[1])); d = math.radians((a[0] - b[0]) / PPD)
    return 6371 * math.acos(max(-1, min(1, math.sin(la) * math.sin(lb) + math.cos(la) * math.cos(lb) * math.cos(d))))
# mean relief, desert and swamp share per sector
h4 = hgt[:l4.shape[0], :l4.shape[1]]; m = l4[:h4.shape[0], :h4.shape[1]] > 0; lb = l4[:h4.shape[0], :h4.shape[1]][m]; c = np.maximum(1, np.bincount(lb, minlength=N + 1))
def mean(a): return np.bincount(lb, a[:h4.shape[0], :h4.shape[1]][m].astype(float), N + 1) / c
mh, md, mw = mean(h4), mean(des), mean(wet)
city_sector = collections.defaultdict(list)
for ct in cities:
    v = int(L[ct['r'], ct['c']]); ct['sector'] = v; 
    if v > 0: city_sector[v].append(ct)
FOREST = {'GERMANY': .3, 'SWEDEN': .7, 'NORWAY': .5, 'FINLAND': .8, 'FI_KARELIA': .8, 'S_RUSSIA_NW': .75, 'S_RUSSIA_C': .35, 'S_BELARUS': .5, 'S_SIBERIA': .8, 'S_FAREAST': .7, 'S_URAL': .6, 'S_VOLGA': .3, 'CANADA_E': .75, 'CANADA_W': .5, 'MANCHURIA': .4, 'P_WBELARUS': .5, 'LATVIA': .4, 'ESTONIA': .5, 'LITHUANIA': .3, 'JAPAN': .5, 'KARAFUTO': .8, 'USA_NE': .5, 'USA_SOUTH': .35, 'ALASKA': .3, 'CZ_BOHEMIA': .3, 'CZ_SUDETEN': .5, 'SK_NORTH': .5, 'CZ_RUTHENIA': .7, 'P_GENGOV': .25, 'ROMANIA': .2, 'KOREA': .4}
rs = np.random.default_rng(41); T = np.zeros(N + 1, int)
for i in range(1, N + 1):
    a = areas[regions[reg[i]]['area']][0]; la = lat_of(cen[i][1]); big = max([x['pop'] for x in city_sector[i]], default=0); r = rs.random()
    if big >= 900000 and km[i] < 30000: t = 9
    elif mh[i] > .40: t = 3
    elif md[i] > .5: t = 6
    elif mw[i] > .35: t = 5
    elif mh[i] > .22: t = 2
    elif la > 66 and km[i] > 20000: t = 7
    elif abs(la) < 11 and r < .62 and a not in ('BR_SOMALIA', 'IT_SOMALIA', 'KENYA'): t = 8
    elif 11 <= la < 24 and 92 < (cen[i][0] / PPD - 168.6) < 128 and r < .4: t = 8
    elif r < FOREST.get(a, .55 if 55 < la < 66 else .15): t = 1
    else: t = 0
    T[i] = t
names_used = collections.Counter()
def nm(n): return NAMES.get(n, (n, n))
# population and industry are spread by city size, area and climate
apop = np.zeros(len(areas)); w_pop = np.zeros(len(regions)); w_ind = np.zeros(len(regions)); rk = np.zeros(len(regions))
HAB = [1, .7, .6, .25, 0, .35, .04, .03, .45, 1.6]
for k, r in enumerate(regions):
    cp = sum(x['pop'] ** .86 for i in r['sectors'] for x in city_sector[i] if x['pop'] > 20000); hab = sum(km[i] * HAB[T[i]] * (.1 if abs(lat_of(cen[i][1])) > 62 else 1) for i in r['sectors'])
    rk[k] = sum(km[i] for i in r['sectors']); w_pop[k] = cp; w_ind[k] = sum(max(0, x['pop'] - 30000) ** 1.05 for i in r['sectors'] for x in city_sector[i]) + 1; r['hab'] = hab
by_area = collections.defaultdict(list)
for k, r in enumerate(regions): by_area[r['area']].append(k)
res = [collections.Counter() for _ in regions]; dep = [d.split('|') for d in DEPOSITS.split('\n')]; missing = []
R = []
for a, ks in sorted(by_area.items()):
    A = areas[a]; pop = float(A[5]); hs = sum(regions[k]['hab'] for k in ks) or 1; cs_ = sum(w_pop[k] for k in ks) or 1; ins = sum(w_ind[k] for k in ks)
    share = {k: .55 * regions[k]['hab'] / hs + .45 * w_pop[k] / cs_ for k in ks}; iw = {k: (.7 * w_ind[k] / ins + .3 * share[k]) for k in ks}
    ti = float(A[6]) * pop / 100000
    for k in ks: regions[k]['pop'] = max(1, round(pop * share[k])); regions[k]['ind'] = ti * iw[k]
    for item in A[7].split():
        n, v = item.split(':'); v = float(v); hit = []
        for d, la, lo in dep:
            if d != n: continue
            x, y = px(float(lo), float(la)); q = int(L[y, x])
            if q <= 0:
                sub = np.array(L[max(0, y - 25):y + 26, max(0, x - 25):x + 26]); yy, xx = np.where(sub > 0)
                if len(yy): j = np.argmin((yy - 25) ** 2 + (xx - 25) ** 2); q = int(sub[yy[j], xx[j]])
            if q > 0 and regions[reg[q]]['area'] == a: hit.append(int(reg[q]))
        if n in ('timber', 'rubber') or not hit:
            if n not in ('timber', 'rubber') : missing.append(A[0] + ':' + n)
            if n == 'timber': hit += sorted(ks, key=lambda k: -sum(km[i] for i in regions[k]['sectors'] if T[i] in (1, 2, 3, 8)))[:4]
            else: hit += sorted(ks, key=lambda k: -regions[k]['hab'])[:3]
        for h in hit: res[h][n] += v / len(hit)
print('deposits placed by area size only:', missing)
coastal = collections.defaultdict(dict); land_adj = []; 
sea_adj = collections.Counter(); RIV = np.array(river)
# river crossings: count border pixels with a river
def border_river():
    out = collections.Counter(); tot = collections.Counter()
    for (A, B, M) in ((L[:, :-1], L[:, 1:], RIV[:, :-1] | RIV[:, 1:]), (L[:-1], L[1:], RIV[:-1] | RIV[1:])):
        A = np.array(A); B = np.array(B); q = (A != B) & (A > 0) & (B > 0); a = np.minimum(A[q], B[q]).astype(np.int64); b = np.maximum(A[q], B[q]).astype(np.int64); k, n = np.unique(a * 100000 + b, return_counts=True); tot.update(dict(zip(k.tolist(), n.tolist())))
        k, n = np.unique((a * 100000 + b)[M[q]], return_counts=True); out.update(dict(zip(k.tolist(), n.tolist())))
    return out, tot
rv, tot = border_river()
for (a, b), n in sorted(adj.items()):
    if a > 0 and b > 0: land_adj.append([a - 1, b - 1, int(min(9999, round(gc(cen[a], cen[b])))), int(rv.get(a * 100000 + b, 0) > .45 * tot.get(a * 100000 + b, 1))])
    elif -1000 < a < 0 and b > 0: coastal[b][-a - 1] = n
    elif -1000 < a < 0 and -1000 < b < 0: sea_adj[(-b - 1, -a - 1)] += n
# straits: land units cross here while the water zone is held
STRAITS = [(41.2, 28.6, 41.1, 29.6), (40.4, 26.6, 40.0, 26.5), (55.7, 13.2, 55.7, 12.1), (55.4, 11.3, 55.3, 10.4), (55.3, 10.2, 55.4, 9.2), (38.2, 15.3, 38.3, 16.0), (45.3, 36.3, 45.2, 37.3), (1.35, 103.85, 1.7, 103.6), (34.2, 132.4, 33.7, 132.8), (34.0, 130.95, 33.7, 130.7), (41.0, 140.4, 41.9, 140.6), (34.6, 135.0, 34.1, 134.5), (-7.2, 112.7, -7.0, 113.4), (40.6, -73.6, 40.9, -73.9), (30.6, 32.0, 30.4, 33.2), (58.0, 24.0, 58.6, 23.6), (54.4, 13.4, 54.2, 13.2), (38.4, 23.7, 38.2, 23.6), (47.0, 142.0, 45.3, 141.8), (52.2, 141.6, 52.3, 142.6), (-54.0, -68.5, -52.6, -70.0), (9.2, 79.9, 9.4, 79.0), (56.2, -5.4, 57.3, -6.2), (45.0, 14.6, 45.3, 14.6), (22.3, 114.17, 22.6, 114.1), (20.0, 110.3, 20.6, 110.2)]
def sector_at(la, lo):
    x, y = px(lo, la); q = int(L[y, x])
    if q <= 0: sub = np.array(L[max(0, y - 30):y + 31, max(0, x - 30):x + 31]); yy, xx = np.where(sub > 0); j = np.argmin((yy - 30) ** 2 + (xx - 30) ** 2); q = int(sub[yy[j], xx[j]])
    return q
have = {(a, b) for a, b, _, _ in land_adj}; straits = []
for la, lo, lb_, lo2 in STRAITS:
    a, b = sorted((sector_at(la, lo), sector_at(lb_, lo2)))
    if a == b or (a - 1, b - 1) in have: continue
    zs = [q for q in coastal[a] if q in coastal[b]] or list(coastal[a]) or [0]; straits.append([a - 1, b - 1, int(round(gc(cen[a], cen[b]))), zs[0]])
print('straits', len(straits))
usedn = collections.Counter(); secname = {}
for k, r in enumerate(regions):
    cs = sorted((x for i in r['sectors'] for x in city_sector[i]), key=lambda x: (-(x['pop'] + (3000000 if x['cap'] else 0)), x['name'])); A = areas[r['area']]
    if cs: top = cs[0]; n = nm(top['name']); ctr = top['sector']
    else:
        ctr = max(r['sectors'], key=lambda i: km[i]); best = min(cities[:3000], key=lambda x: (x['r'] - cen[ctr][1]) ** 2 + (x['c'] - cen[ctr][0]) ** 2); q = nm(best['name']); dy = best['r'] - cen[ctr][1]; dx = cen[ctr][0] - best['c']
        d = ('Sever', 'North') if dy > abs(dx) else ('Jih', 'South') if -dy > abs(dx) else ('Východ', 'East') if dx > 0 else ('Západ', 'West'); n = (q[0] + ' – ' + d[0].lower(), q[1] + ' ' + d[1])
    usedn[n[1]] += 1
    if usedn[n[1]] > 1: n = (n[0] + ' ' + 'I' * usedn[n[1]], n[1] + ' ' + 'I' * usedn[n[1]])
    co = collections.Counter(); 
    for i in r['sectors']:
        for q, c_ in coastal[i].items(): co[q] += c_
    port = None
    if co:
        # port: biggest coastal city, otherwise the capital sector if coastal
        cc = [x for x in cs if coastal[x['sector']]]; ps = cc[0]['sector'] if cc and cc[0]['pop'] > 15000 else (ctr if coastal[ctr] else max((i for i in r['sectors'] if coastal[i]), key=lambda i: sum(coastal[i].values())))
        pz = max(coastal[ps], key=lambda q: coastal[ps][q]); pp = cc[0]['pop'] if cc else 0; port = [ps - 1, pz, 1 + int(pp > 60000) + int(pp > 250000) + int(pp > 800000) + int(pp > 2000000)]
    dens_ = r['pop'] / max(1, rk[k] / 1000); base = {'E': 5}.get('', 0); ind100 = float(A[6]); infra = min(9, max(1, int(round(1 + ind100 / 16 + min(3, math.log10(1 + dens_) * 1.3)))))
    R.append(dict(cs=n[0], en=n[1], area=r['area'], sectors=[i - 1 for i in r['sectors']], center=ctr - 1, pop=r['pop'], ind=round(r['ind'], 2), infra=infra, zones=sorted(int(q) for q, c_ in co.items() if c_ > 6), port=port, res={n_: round(v, 2) for n_, v in sorted(res[k].items())}, km2=int(rk[k]),
        cities=[[nm(x['name'])[0], nm(x['name'])[1], round(x['c'] / PPD, 3), round(x['r'] / PPD, 3), int(x['pop'] / 1000), x['sector'] - 1, int(bool(x['cap']))] for x in cs[:6] if x['pop'] >= 5000 or x is cs[0]]))
    for i in r['sectors']:
        q = sorted(city_sector[i], key=lambda x: -x['pop'])
        if q: secname[i] = nm(q[0]['name'])
sn_cs, sn_en = [], []
for i in range(1, N + 1):
    if i in secname: a, b = secname[i]
    else:
        r = R[reg[i]]; c0 = cen[r['center'] + 1]; dx, dy = cen[i][0] - c0[0], c0[1] - cen[i][1]; ang = math.degrees(math.atan2(dy, dx)) % 360; j = int((ang + 22.5) // 45) % 8
        a = r['cs'] + ' – ' + ['východ', 'severovýchod', 'sever', 'severozápad', 'západ', 'jihozápad', 'jih', 'jihovýchod'][j]; b = r['en'] + ' ' + ['E', 'NE', 'N', 'NW', 'W', 'SW', 'S', 'SE'][j]
    sn_cs.append(a); sn_en.append(b)
# sea zones
sl = np.array(L[::8, ::8]); Z = []; ylat = np.array([lat_of(y * 8) for y in range(sl.shape[0])])
area_ = np.bincount((-sl[(sl < 0) & (sl > -1000)]) - 1, (np.cos(np.radians(ylat))[:, None] * np.ones(sl.shape[1]))[(sl < 0) & (sl > -1000)] ** 2 * (8 * 111.3 / PPD) ** 2, len(seas))
for i, q in enumerate(seas):
    x, y = px(float(q[3]), float(q[2])); Z.append(dict(cs=q[0], en=q[1], x=round(x / PPD, 3), y=round(y / PPD, 3), lat=float(q[2]), km2=int(area_[i]), deep=int(area_[i] > 1600000)))
def zi(en): return next(i for i, q in enumerate(seas) if q[1] == en)
SL = []
for (a, b), n in sorted(sea_adj.items()):
    if n < 6: continue
    A = (Z[a]['x'] * PPD, Z[a]['y'] * PPD); B = (Z[b]['x'] * PPD, Z[b]['y'] * PPD); SL.append([a, b, int(round(gc(A, B))), ''])
hv = {(a, b) for a, b, _, _ in SL}
for a, b, t in (('Levantine Sea', 'Northern Red Sea', 'suez'), ('Panama Atlantic Coast', 'Gulf of Panama', 'panama'), ('German Bight', 'Western Baltic', 'kiel'), ('Sea of Marmara', 'Aegean Sea', 'straits'), ('Sea of Marmara', 'Western Black Sea', 'straits'), ('Eastern Black Sea', 'Sea of Azov', ''), ('Skagerrak and Kattegat', 'Western Baltic', 'sound'), ('Southern North Sea', 'English Channel', ''), ('Strait of Gibraltar', 'Alboran Sea', 'gibraltar'), ('Southern Red Sea', 'Gulf of Aden', ''), ('Persian Gulf', 'Gulf of Oman', ''), ('Gulf of California', 'Mexican Pacific Coast', ''), ('Gulf of St Lawrence', 'Grand Banks', ''), ('Kara Sea', 'Laptev Sea', '')):
    a, b = zi(a), zi(b); k = (min(a, b), max(a, b)); ex = [q for q in SL if (min(q[0], q[1]), max(q[0], q[1])) == k]
    if ex: ex[0][3] = t
    else: SL.append([k[0], k[1], int(round(gc((Z[a]['x'] * PPD, Z[a]['y'] * PPD), (Z[b]['x'] * PPD, Z[b]['y'] * PPD)))), t])
# reachability of the zones
g = collections.defaultdict(set)
for a, b, _, _ in SL: g[a].add(b); g[b].add(a)
seen = {0}; st = [0]
while st:
    for q in g[st.pop()]:
        if q not in seen: seen.add(q); st.append(q)
print('unreachable zones', [seas[i][1] for i in range(len(seas)) if i not in seen])
out = dict(schema=1, width=360.0, height=round(H / PPD, 4), yTop=YT, lonCut=-168.6,
    areas=[dict(id=a[0], own37=a[1], ctl37=a[2], own41=a[3], ctl41=a[4], ind=int(a[6])) for a in areas], regions=R,
    sectors=dict(region=[int(reg[i]) for i in range(1, N + 1)], x=[round(cen[i][0] / PPD, 3) for i in range(1, N + 1)], y=[round(cen[i][1] / PPD, 3) for i in range(1, N + 1)], lat=[round(lat_of(cen[i][1]), 1) for i in range(1, N + 1)], km2=[int(km[i]) for i in range(1, N + 1)], terrain=[int(t) for t in T[1:]], height=[int(100 * v) for v in mh[1:]], cs=sn_cs, en=sn_en),
    adjacency=land_adj, straits=straits, coasts=[[i - 1, int(q)] for i in range(1, N + 1) for q, c_ in sorted(coastal[i].items()) if c_ > 4], seas=Z, seaLinks=SL)
import exonyms; exonyms.apply(out)
json.dump(out, open(ROOT + '/data/map/world.json', 'w'), ensure_ascii=False, separators=(',', ':'))
print('regions', len(R), 'sectors', N, 'links', len(land_adj), 'sea links', len(SL), 'terrain', np.bincount(T[1:]).tolist(), 'pop', sum(r['pop'] for r in R), 'ind', sum(r['ind'] for r in R))
iso = [i for i in range(N) if not any(True for _ in [0]) ]
