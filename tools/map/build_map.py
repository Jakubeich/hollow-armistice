#!/usr/bin/env python3
"""Builds the world map from public domain Natural Earth data and our own historical area definitions.
Output: data/map/*.json, data/map/geometry.bin, src/Client/assets/map/*.png. Deterministic (fixed seeds)."""
import json, math, os, sys, time, struct, heapq, collections
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
Image.MAX_IMAGE_PIXELS = None
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); sys.path.insert(0, HERE)
from areas import AREAS, DEFAULT, BY_NAME, BY_POLYGON
from seas import SEAS
from names import NAMES
NE = ROOT + '/.cache/ne/'; t0 = time.time()
def log(*a): print(f'[{time.time()-t0:6.1f}s]', *a, flush=True)
W = 16384; LON0 = -168.6; LAT_TOP, LAT_BOT = 80.0, -57.0; PPD = W / 360.0
def mil(lat): return 1.25 * math.log(math.tan(math.pi / 4 + 0.4 * math.radians(lat))) * 180 / math.pi
def unmil(y): return math.degrees((math.atan(math.exp(math.radians(y) / 1.25)) - math.pi / 4) / 0.4)
YT = mil(LAT_TOP); YB = mil(LAT_BOT); H = int(round((YT - YB) * PPD))
def px(lon, lat): return (((lon - LON0) % 360.0) * PPD, (YT - mil(max(-88, min(88, lat)))) * PPD)
row_lat = np.array([unmil(YT - (r + 0.5) / PPD) for r in range(H)]); coslat = np.cos(np.radians(row_lat))
# km2 of a pixel in each row
dlat = np.abs(np.gradient(row_lat)); row_km2 = (dlat * 111.2) * (360.0 / W * 111.32 * coslat)
log('raster', W, H)
def load(n): return json.load(open(NE + n + '.geojson'))['features']
def rings(g):
    if g is None: return
    for poly in ([g['coordinates']] if g['type'] == 'Polygon' else g['coordinates'] if g['type'] == 'MultiPolygon' else []):
        yield poly
def unwrap(pts):
    """Keep polygons that touch the map seam on one side."""
    xs = [p[0] for p in pts]
    if max(xs) - min(xs) > W * 0.5: return [(x - W if x > W / 2 else x, y) for x, y in pts]
    return pts
def fill(draw, poly, val, holes=False, hole_val=0):
    p = unwrap([px(*c[:2]) for c in poly[0]])
    if len(p) >= 3: draw.polygon(p, fill=val)
    if p and min(x for x, _ in p) < 0: draw.polygon([(x + W, y) for x, y in p], fill=val)
    if holes:
        for h in poly[1:]:
            q = unwrap([px(*c[:2]) for c in h])
            if len(q) >= 3: draw.polygon(q, fill=hole_val)

areas = [l.split('|') for l in AREAS.split('\n')]; aidx = {a[0]: i for i, a in enumerate(areas)}
byname = {(c, n): a for c, ns, a in BY_NAME for n in ns.split(';')}
# ---------------------------------------------------------------- modern provinces
feats = [f for f in load('ne_10m_admin_1_states_provinces') if f['properties']['adm0_a3'] in DEFAULT and f['geometry']]
def bbox_area(f):
    s = 0
    for poly in rings(f['geometry']):
        q = [px(*c[:2]) for c in poly[0]]; s += abs(sum(q[i][0] * q[i - 1][1] - q[i - 1][0] * q[i][1] for i in range(len(q)))) / 2
    return s
feats.sort(key=lambda f: (-bbox_area(f), f['properties']['adm1_code']))
im = Image.new('I;16', (W, H), 0); dr = ImageDraw.Draw(im); unit_area = [0]; unit_name = ['']
for i, f in enumerate(feats, 1):
    p = f['properties']; unit_area.append(aidx[byname.get((p['adm0_a3'], p['name']), DEFAULT[p['adm0_a3']])]); unit_name.append(p.get('name_en') or p['name'] or p['admin'])
    for poly in rings(f['geometry']): fill(dr, poly, i)
unit = np.array(im, dtype=np.uint16); log('units', len(feats), 'land px', int((unit > 0).sum()))
area = np.array(unit_area, dtype=np.int16)[unit]; area[unit == 0] = -1
for froms, mode, poly, to in BY_POLYGON:
    pts = [px(*c) for c in poly]; x0 = int(min(p[0] for p in pts)) - 2; x1 = int(max(p[0] for p in pts)) + 3; y0 = int(min(p[1] for p in pts)) - 2; y1 = int(max(p[1] for p in pts)) + 3
    if mode == '~':  # everything of the source area OUTSIDE the polygon
        a = areas_mask = np.isin(area, [aidx[x] for x in froms]); rr, cc = np.where(a); x0, x1, y0, y1 = cc.min(), cc.max() + 1, rr.min(), rr.max() + 1
    m = Image.new('1', (x1 - x0, y1 - y0)); ImageDraw.Draw(m).polygon([(x - x0, y - y0) for x, y in pts], fill=1); m = np.array(m)
    if mode == '~': m = ~m
    sub = area[y0:y1, x0:x1]; sub[m & np.isin(sub, [aidx[x] for x in froms])] = aidx[to]
cnt = np.bincount(area[area >= 0], minlength=len(areas)); log('areas without pixels:', [areas[i][0] for i in np.where(cnt == 0)[0]])
# ---------------------------------------------------------------- lakes, rivers
im = Image.new('L', (W, H), 0); dr = ImageDraw.Draw(im); nl = 0
for f in load('ne_50m_lakes'):
    if f['properties'].get('scalerank', 9) > 2 and f['properties'].get('name') not in ('Lake Balaton', 'IJsselmeer', 'Lake Peipus'): continue
    for poly in rings(f['geometry']):
        if len(poly[0]) > 6: fill(dr, poly, 1, True, 0); nl += 1
lake = np.array(im) > 0
# islands of the sea bays must stay land; caspian is a sea, not a lake
im = Image.new('L', (W, H), 0); dr = ImageDraw.Draw(im); rivers = []
for f in load('ne_50m_rivers_lake_centerlines'):
    g = f['geometry']; sr = f['properties'].get('scalerank', 9)
    if g is None or sr > 6: continue
    for ln in ([g['coordinates']] if g['type'] == 'LineString' else g['coordinates']):
        q = unwrap([px(*c[:2]) for c in ln]); dr.line(q, fill=1, width=2); rivers.append((sr, q))
river = np.array(im) > 0; log('lakes', nl, 'rivers', len(rivers))
# ---------------------------------------------------------------- relief (quarter resolution)
RW = W // 4; RH = H // 4
def low_mask(sel):
    im = Image.new('L', (RW, RH), 0); d = ImageDraw.Draw(im)
    for poly, v in sel:
        q = unwrap([px(*c[:2]) for c in poly[0]]); q = [(x / 4, y / 4) for x, y in q]
        if len(q) > 2: d.polygon(q, fill=v); 
        if q and min(x for x, _ in q) < 0: d.polygon([(x + RW, y) for x, y in q], fill=v)
    return im
geo = load('ne_10m_geography_regions_polys'); HIGH = {'HIMALAYAS': 255, 'ANDES': 235, 'ALPS': 225, 'KARAKORAM': 255, 'HINDU KUSH': 235, 'PAMIRS': 245, 'TIAN SHAN': 230, 'KUNLUN MOUNTAINS': 235, 'CAUCASUS MTS.': 225, 'ROCKY MOUNTAINS': 205}
mt = []; plateau = []; desert = []; wet = []; tundra = []
for f in geo:
    p = f['properties']; c = p['FEATURECLA']; n = (p.get('NAME') or p.get('name') or '').upper()
    for poly in rings(f['geometry']):
        if c == 'Range/mtn': mt.append((poly, HIGH.get(n, 150)))
        elif c == 'Plateau': plateau.append((poly, 230 if 'TIBET' in n else 90))
        elif c == 'Desert': desert.append((poly, 255))
        elif c == 'Wetlands': wet.append((poly, 255))
        elif c == 'Tundra': tundra.append((poly, 255))
rng = np.random.default_rng(1937)
def noise(scale, seed):
    r = np.random.default_rng(seed); g = r.random((RH // scale + 3, RW // scale + 3)).astype(np.float32); g[:, -2:] = g[:, :2]
    return np.asarray(Image.fromarray(g).resize((RW, RH), Image.BICUBIC, box=(0.5, 0.5, 0.5 + RW / scale, 0.5 + RH / scale)))
mi = low_mask(sorted(mt, key=lambda t: t[1])); pi = low_mask(plateau)
def blur(im, r): return np.asarray(im.filter(ImageFilter.GaussianBlur(r)), dtype=np.float32) / 255
ridge = sum((1 - np.abs(2 * noise(s, 10 + s) - 1)) * w for s, w in ((48, .35), (22, .3), (10, .2), (5, .15)))
base = noise(90, 3) * .5 + noise(34, 4) * .3 + noise(12, 5) * .2
hgt = blur(mi, 3) * .45 + blur(mi, 9) * .55; hgt = hgt * (0.35 + 1.05 * ridge) + blur(pi, 8) * .55 * (0.7 + .5 * base) + np.clip(base - .42, 0, 1) * .42 + .03
land_low = (np.asarray(Image.fromarray(((area >= 0) & ~lake).astype(np.uint8) * 255).resize((RW, RH), Image.BOX), dtype=np.float32) / 255)
hgt = np.clip(hgt * np.clip(np.asarray(Image.fromarray((land_low * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)), dtype=np.float32) / 255 * 1.5 - .45, 0, 1), 0, 1)
os.makedirs(ROOT + '/src/Client/assets/map', exist_ok=True); os.makedirs(ROOT + '/data/map', exist_ok=True)
Image.fromarray((np.sqrt(hgt) * 255).astype(np.uint8)).save(ROOT + '/src/Client/assets/map/height.png'); log('relief')
des = np.asarray(low_mask(desert)) > 0; wetm = np.asarray(low_mask(wet)) > 0
# ---------------------------------------------------------------- density: km2 per sector
DENS = {}
def dens(names, v):
    for n in names.split(): DENS[n] = v
dens('GERMANY G_SILESIA G_POMERANIA G_EASTPRUSSIA DANZIG F_OCC F_ALSACE F_FREE', 4300); dens('CZ_BOHEMIA CZ_SUDETEN CZ_TESIN SK_NORTH SK_SOUTH CZ_RUTHENIA AUSTRIA', 2300); dens('BELGIUM NETHERLANDS LUXEMBOURG SWITZERLAND', 3000)
dens('P_WARTHE P_SILESIA P_CORRIDOR P_GENGOV P_BIALYSTOK P_VILNIUS P_WBELARUS P_WUKRAINE HUNGARY', 4300); dens('GREATBRITAIN ITALY I_ISTRIA N_IRELAND', 4600); dens('IRELAND LITHUANIA LATVIA ESTONIA L_MEMEL DENMARK R_SDOBRUJA R_NTRANS ROMANIA R_BESSARABIA R_BUKOVINA R_BUDJAK BULGARIA ALBANIA Y_SLOVENIA_N Y_SLOVENIA_S Y_DALMATIA Y_CROATIA Y_BACKA Y_SERBIA Y_MONTENEGRO Y_MACEDONIA G_MAINLAND G_WEST G_THRACE G_CRETE PORTUGAL SPAIN_NAT SPAIN_NORTH SPAIN_REP', 6000)
dens('SWEDEN NORWAY FINLAND FI_KARELIA FI_PETSAMO', 14000); dens('ICELAND', 26000); dens('GREENLAND', 160000); dens('TURKEY', 13000); dens('S_UKRAINE S_BELARUS S_CRIMEA', 8000); dens('S_RUSSIA_C', 10500); dens('S_RUSSIA_NW S_RUSSIA_S S_VOLGA S_CAUCASUS', 14000); dens('S_URAL', 24000); dens('S_CENTRALASIA', 58000); dens('S_SIBERIA S_FAREAST', 100000)
dens('MONGOLIA', 75000); dens('TANNU', 60000); dens('XINJIANG TIBET C_GANSU', 70000); dens('MANCHURIA MENGJIANG C_YUNNAN C_GUIZHOU C_SICHUAN C_GUANGXI C_SHAANXI C_YANAN', 21000); dens('JAPAN TAIWAN KWANTUNG', 6500); dens('KOREA KARAFUTO', 9500)
dens('NEPAL BHUTAN CEYLON', 18000); dens('AFGHANISTAN IRAN', 34000); dens('IRAQ SYRIA PALESTINE CYPRUS KUWAIT', 15000); dens('SAUDI YEMEN ADEN OMAN GULF', 70000); dens('EGYPT LIBYA TUNISIA ALGERIA MOROCCO SP_MOROCCO', 26000); dens('ETHIOPIA ERITREA BR_SOMALIA IT_SOMALIA DJIBOUTI', 45000)
dens('USA_NE', 17000); dens('USA_MIDWEST USA_SOUTH', 24000); dens('USA_WEST', 38000); dens('ALASKA', 130000); dens('CANADA_E CANADA_W', 90000); dens('NEWFOUNDLAND', 60000); dens('MEXICO', 34000); dens('GUATEMALA HONDURAS SALVADOR NICARAGUA COSTARICA PANAMA CUBA HAITI DOMINICANA BR_HONDURAS PUERTORICO', 17000)
dens('BRAZIL_SE', 42000); dens('BRAZIL_NE', 60000); dens('BRAZIL_N', 170000); dens('ARGENTINA CHILE URUGUAY', 42000); dens('AUSTRALIA_E', 52000); dens('AUSTRALIA_W', 150000); dens('NEWZEALAND', 15000); dens('RAJ_NORTH RAJ_GANGES RAJ_SOUTH', 19000); dens('SOUTHAFRICA', 38000)
dens('SIAM INDOCHINA_N INDOCHINA_S BURMA MALAYA N_BORNEO PHILIPPINES NEI_SUMATRA NEI_JAVA', 15000); dens('NEI_BORNEO NEI_EAST NEWGUINEA', 32000)
dv = np.array([DENS.get(a[0], 21000 if a[0].startswith('C_') else 62000) for a in areas], dtype=np.float64)
wrow = row_km2.copy(); la = np.abs(row_lat); fac = np.where(row_lat > 66, .22, np.where(row_lat > 60, .5, 1.0))
SCAND = {aidx[n] for n in ('SWEDEN', 'NORWAY', 'FINLAND', 'FI_PETSAMO', 'FI_KARELIA', 'ICELAND')}
landmask = (area >= 0) & ~lake
SCALE = float(os.environ.get('SCALE', '1.32'))
def pix_weight(rr, cc, a):
    w = row_km2[rr] / dv[a] * (np.where(row_lat[rr] > 66, .6, 1.0) if a in SCAND else fac[rr])
    w = np.where(des[np.minimum(rr // 4, RH - 1), np.minimum(cc // 4, RW - 1)], w * .4, w)
    return w * SCALE
# ---------------------------------------------------------------- cities
SKIP = {'Shenzhen', 'Dongguan', 'Zhongshan', 'Zhuhai', 'Zhu Hai', 'Brasilia', 'Abuja', 'Abu Dhabi', 'Naypyidaw', 'Nay Pyi Taw', 'Halle-Neustadt', 'Las Vegas', 'Cancun', 'Islamabad', 'Ciudad del Este', 'Ciudad Guayana', 'Karaj', 'Putrajaya', 'Cotabato'}
cities = []
for f in load('ne_10m_populated_places_simple'):
    p = f['properties']
    if p['name'] in SKIP or p['adm0_a3'] == 'ATA': continue
    x, y = px(p['longitude'], p['latitude']); r, c = int(y), int(x) % W
    if not (0 <= r < H): continue
    if not landmask[r, c]:
        best = None
        for d in range(1, 9):
            sub = landmask[max(0, r - d):r + d + 1, max(0, c - d):c + d + 1]
            if sub.any(): rr, cc = np.where(sub); k = np.argmin((rr + max(0, r - d) - r) ** 2 + (cc + max(0, c - d) - c) ** 2); best = (rr[k] + max(0, r - d), cc[k] + max(0, c - d)); break
        if best is None: continue
        r, c = best
    cities.append(dict(name=p['name'], ascii=p['nameascii'], pop=max(p['pop_max'], 1000), r=int(r), c=int(c), cap=p['adm0cap'], lat=p['latitude'], lon=p['longitude']))
cities.sort(key=lambda c: (-c['pop'], c['name'])); log('cities', len(cities))
# ---------------------------------------------------------------- regions and sectors
def kmeans(x, y, w, k, seed, init=None, it=14):
    n = len(x); r = np.random.default_rng(seed)
    if k <= 1: return np.array([np.average(x, weights=w)]), np.array([np.average(y, weights=w)])
    if n > 30000: s = r.choice(n, 30000, replace=False, p=w / w.sum()); sx, sy, sw = x[s], y[s], np.ones(30000)
    else: sx, sy, sw = x, y, w
    cx = []; cy = []
    if init is not None:
        for ix, iy in init[:max(1, k // 2)]: cx.append(ix); cy.append(iy)
    if not cx: j = r.choice(len(sx), p=sw / sw.sum()); cx.append(sx[j]); cy.append(sy[j])
    d = np.min([(sx - a) ** 2 + (sy - b) ** 2 for a, b in zip(cx, cy)], axis=0)
    while len(cx) < k:
        p = d * sw; t = p.sum(); j = r.choice(len(sx), p=p / t) if t > 0 else r.integers(len(sx)); cx.append(sx[j]); cy.append(sy[j]); d = np.minimum(d, (sx - sx[j]) ** 2 + (sy - sy[j]) ** 2)
    cx = np.array(cx); cy = np.array(cy)
    for _ in range(it):
        lab = nearest(sx, sy, cx, cy); ww = np.bincount(lab, sw, k); ok = ww > 0
        cx[ok] = (np.bincount(lab, sx * sw, k)[ok] / ww[ok]); cy[ok] = (np.bincount(lab, sy * sw, k)[ok] / ww[ok])
    return cx, cy
def nearest(x, y, cx, cy):
    out = np.empty(len(x), np.int32); st = max(1, 4000000 // len(cx))
    for i in range(0, len(x), st): out[i:i + st] = np.argmin((x[i:i + st, None] - cx) ** 2 + (y[i:i + st, None] - cy) ** 2, axis=1)
    return out
label = np.zeros((H, W), np.int16); region_of = [None]; regions = []; order = np.argsort(np.where(landmask, area, 32000).ravel(), kind='stable'); flat = np.where(landmask, area, 32000).ravel()[order]
bounds = np.searchsorted(flat, np.arange(len(areas) + 1)); per_region = 7.5
city_at = collections.defaultdict(list)
for ci in cities: city_at[int(area[ci['r'], ci['c']])].append(ci)
for a in range(len(areas)):
    idx = order[bounds[a]:bounds[a + 1]]
    if len(idx) == 0: continue
    rr = idx // W; cc = idx % W; w = pix_weight(rr, cc, a); tot = w.sum(); R = max(1, int(round(tot / per_region)))
    X = cc / PPD * coslat[rr]; Y = -row_lat[rr].astype(np.float64); un = unit[rr, cc]
    lonc = np.average(cc, weights=w); X = (cc - lonc) / PPD * coslat[rr]
    # atoms
    atom = np.zeros(len(idx), np.int32); na = 0; us, inv = np.unique(un, return_inverse=True); uw = np.bincount(inv, w)
    for j in range(len(us)):
        m = np.where(inv == j)[0]; parts = int(round(uw[j] / per_region)) if uw[j] > per_region * 1.5 else 1
        if parts > 1: cx, cy = kmeans(X[m], Y[m], w[m], parts, 100 + a * 7 + j); atom[m] = na + nearest(X[m], Y[m], cx, cy)
        else: atom[m] = na
        na += parts
    aw = np.bincount(atom, w, na); ax = np.bincount(atom, X * w, na) / np.maximum(aw, 1e-12); ay = np.bincount(atom, Y * w, na) / np.maximum(aw, 1e-12)
    alive = [i for i in range(na) if aw[i] > 0]; parent = list(range(na))
    # touching atoms
    lab = np.full((rr.max() - rr.min() + 2, cc.max() - cc.min() + 2), -1, np.int32); lab[rr - rr.min(), cc - cc.min()] = atom; touch = collections.defaultdict(set)
    for u, v in ((lab[:, :-1], lab[:, 1:]), (lab[:-1], lab[1:])):
        m = (u != v) & (u >= 0) & (v >= 0); 
        for p, q in set(zip(u[m].tolist(), v[m].tolist())): touch[p].add(q); touch[q].add(p)
    while len(alive) > R:
        s = min(alive, key=lambda i: (aw[i], i)); nb = [t for t in touch[s] if t in set(alive) and t != s] if len(alive) < 400 else [t for t in touch[s] if t != s]
        nb = [t for t in nb if parent[t] == t]
        if nb: t = min(nb, key=lambda i: (aw[i] * 1.0 + 3 * math.hypot(ax[i] - ax[s], ay[i] - ay[s]) / (1 + math.sqrt(dv[a]) / 111), i))
        else: t = min((i for i in alive if i != s), key=lambda i: (math.hypot(ax[i] - ax[s], ay[i] - ay[s]), i))
        ax[t] = (ax[t] * aw[t] + ax[s] * aw[s]) / (aw[t] + aw[s]); ay[t] = (ay[t] * aw[t] + ay[s] * aw[s]) / (aw[t] + aw[s]); aw[t] += aw[s]; parent[s] = t; alive.remove(s)
        for q in touch[s]: 
            if q != t: touch[q].discard(s); touch[q].add(t); touch[t].add(q)
        touch[t].discard(s); touch[t].discard(t)
    def root(i):
        while parent[i] != i: i = parent[i]
        return i
    rmap = np.array([root(i) for i in range(na)]); reg = rmap[atom]
    for g in sorted(alive):
        m = np.where(reg == g)[0]; k = max(1, int(round(w[m].sum())))
        rid = len(regions); inside = set(idx[m].tolist()) if len(m) < 200000 else None
        cs = [c for c in city_at[a] if ((c['r'] * W + c['c']) in inside if inside is not None else reg[np.searchsorted(idx, c['r'] * W + c['c'])] == g)]
        init = [((c['c'] - lonc) / PPD * coslat[c['r']], -row_lat[c['r']]) for c in cs[:max(1, k // 3)]]
        cx, cy = kmeans(X[m], Y[m], w[m], k, 5000 + rid, init); sl = nearest(X[m], Y[m], cx, cy); u2, sl = np.unique(sl, return_inverse=True); first = len(region_of)
        label[rr[m], cc[m]] = first + sl; region_of += [rid] * len(u2); regions.append(dict(area=a, sectors=list(range(first, first + len(u2)))))
N = len(region_of) - 1; log('regions', len(regions), 'sectors', N)
# ---------------------------------------------------------------- sea zones on a coarse grid (no travel over land)
SW = 4096; SH = H * SW // W; f4 = W // SW
seas = [l.split('|') for l in SEAS.split('\n')]
landf = landmask | lake; wat = (~landf[:SH * f4, :SW * f4]).reshape(SH, f4, SW, f4).mean(axis=(1, 3)) > 0.30
sz = np.zeros((SH, SW), np.int16); dist = np.full((SH, SW), np.inf); hq = []
for i, s in enumerate(seas, 1):
    x, y = px(float(s[3]), float(s[2])); r, c = min(SH - 1, int(y / f4)), int(x / f4) % SW
    if not wat[r, c]:
        rr, cc = np.where(wat[max(0, r - 40):r + 40, max(0, c - 40):c + 40]); k = np.argmin((rr - min(40, r)) ** 2 + (cc - min(40, c)) ** 2); r = max(0, r - 40) + rr[k]; c = max(0, c - 40) + cc[k]
    dist[r, c] = 0; heapq.heappush(hq, (0.0, i, int(r), int(c)))
cl = np.cos(np.radians([unmil(YT - (r + .5) * f4 / PPD) for r in range(SH)])).tolist(); watl = wat.tolist(); D = dist; done = np.zeros((SH, SW), bool)
while hq:
    d, i, r, c = heapq.heappop(hq)
    if done[r, c]: continue
    done[r, c] = True; sz[r, c] = i; k = cl[r]
    for dr_, dc_, q in ((0, 1, k), (0, -1, k), (1, 0, k), (-1, 0, k), (1, 1, k * 1.414), (1, -1, k * 1.414), (-1, 1, k * 1.414), (-1, -1, k * 1.414)):
        r2 = r + dr_; c2 = (c + dc_) % SW
        if 0 <= r2 < SH and not done[r2, c2] and watl[r2][c2]:
            if d + q < D[r2, c2]: D[r2, c2] = d + q; heapq.heappush(hq, (d + q, i, r2, c2))
# smooth the coarse borders and copy to full resolution
up = np.repeat(np.repeat(sz, f4, 0), f4, 1); up = np.pad(up, ((0, H - up.shape[0]), (0, 0)), mode='edge')
jit = (noise(6, 77) * 2 - 1); full_r = np.arange(H)[:, None]; 
for _ in range(60):   # bays narrower than a coarse cell take the neighbouring zone
    gap = (up == 0) & ~landf
    if not gap.any(): break
    g = np.maximum.reduce([np.roll(up, 1, 0), np.roll(up, -1, 0), np.roll(up, 1, 1), np.roll(up, -1, 1)]); up[gap] = g[gap]
up[landf] = 0; log('sea zones', len(set(np.unique(up)) - {0}), 'unassigned water px', int(((up == 0) & ~landf).sum()))
L = np.where(label > 0, label, np.where(lake, -1000, np.where(up > 0, -up, -1000))).astype(np.int16)
small = sz.copy(); 
for _ in range(3):
    g = np.maximum.reduce([np.roll(small, 1, 0), np.roll(small, -1, 0), np.roll(small, 1, 1), np.roll(small, -1, 1)]); small[small == 0] = g[small == 0]
Image.fromarray(small.astype(np.uint8)).save(ROOT + '/src/Client/assets/map/seazones.png')
# ---------------------------------------------------------------- adjacency
def pairs(u, v):
    m = u != v; a = np.minimum(u[m], v[m]).astype(np.int64); b = np.maximum(u[m], v[m]).astype(np.int64); k, n = np.unique((a + 2000) * 100000 + b + 2000, return_counts=True)
    return {(int(x // 100000) - 2000, int(x % 100000) - 2000): int(c) for x, c in zip(k, n)}
adj = collections.Counter(pairs(L[:, :-1], L[:, 1:])); adj.update(pairs(L[:-1], L[1:])); adj.update(pairs(L[:, -1], L[:, 0]))
ys, xs = np.nonzero(L > 0); lb = L[ys, xs]; km = np.bincount(lb, row_km2[ys], N + 1); pxn = np.bincount(lb, minlength=N + 1)
cxm = np.bincount(lb, xs, N + 1) / np.maximum(1, pxn); cym = np.bincount(lb, ys, N + 1) / np.maximum(1, pxn)
# centre = own pixel closest to the centroid
ordr = np.argsort(lb, kind='stable'); st = np.searchsorted(lb[ordr], np.arange(1, N + 2)); cen = np.zeros((N + 1, 2), int)
for i in range(1, N + 1):
    s = ordr[st[i - 1]:st[i]]; j = s[np.argmin((xs[s] - cxm[i]) ** 2 + (ys[s] - cym[i]) ** 2)]; cen[i] = (xs[j], ys[j])
log('adjacency', len(adj))
# ---------------------------------------------------------------- borders as shared arcs
P = np.pad(L, 1, constant_values=-2000); Wv = W + 1
ve = np.argwhere(P[1:-1, :-1] != P[1:-1, 1:]); he = np.argwhere(P[:-1, 1:-1] != P[1:, 1:-1])
e0 = np.concatenate([ve[:, 0] * Wv + ve[:, 1], he[:, 0] * Wv + he[:, 1]]); e1 = np.concatenate([(ve[:, 0] + 1) * Wv + ve[:, 1], he[:, 0] * Wv + he[:, 1] + 1])
# left/right label seen when walking from e0 to e1 (y grows down)
lv = P[ve[:, 0] + 1, ve[:, 1] + 1]; rv = P[ve[:, 0] + 1, ve[:, 1]]; lh = P[he[:, 0], he[:, 1] + 1]; rh = P[he[:, 0] + 1, he[:, 1] + 1]
left = np.concatenate([lv, lh]); right = np.concatenate([rv, rh]); E = len(e0); log('border edges', E)
inc_v = np.concatenate([e0, e1]); inc_e = np.concatenate([np.arange(E), np.arange(E)]); o = np.argsort(inc_v, kind='stable'); inc_v = inc_v[o]; inc_e = inc_e[o]
vs, vst, vn = np.unique(inc_v, return_index=True, return_counts=True); pos = {int(v): (int(s), int(n)) for v, s, n in zip(vs, vst, vn)}
inc = inc_e.tolist(); a0 = e0.tolist(); a1 = e1.tolist(); used = bytearray(E); arcs = []
def walk(v, e):
    chain = [v]; first = e; fwd = a0[e] == v
    while True:
        used[e] = 1; v = a1[e] if a0[e] == v else a0[e]; chain.append(v); s, n = pos[v]
        if n != 2: break
        e2 = inc[s] if inc[s] != e else inc[s + 1]
        if used[e2]: break
        e = e2
    l, r = int(left[first]), int(right[first])
    return chain, (l, r) if fwd else (r, l)
for v, s, n in zip(vs.tolist(), vst.tolist(), vn.tolist()):
    if n != 2:
        for k in range(s, s + n):
            if not used[inc[k]]: arcs.append(walk(v, inc[k]))
for e in range(E):
    if not used[e]: arcs.append(walk(a0[e], e))
log('arcs', len(arcs))
def simplify(pts, eps):
    n = len(pts); keep = np.zeros(n, bool); keep[0] = keep[-1] = True; stack = [(0, n - 1)]
    while stack:
        i, j = stack.pop()
        if j - i < 2: continue
        a, b = pts[i], pts[j]; d = b - a; q = pts[i + 1:j] - a; ln = math.hypot(*d)
        dd = np.abs(d[0] * q[:, 1] - d[1] * q[:, 0]) / ln if ln > 1e-9 else np.hypot(q[:, 0], q[:, 1]); k = int(np.argmax(dd))
        if dd[k] > eps: k += i + 1; keep[k] = True; stack += [(i, k), (k, j)]
    return pts[keep]
npt = 0
with open(ROOT + '/data/map/geometry.bin', 'wb') as out:
    out.write(b'KHGEO1\0\0' + struct.pack('<iii', len(arcs), W, H))
    for chain, (l, r) in arcs:
        c = np.array(chain); p = np.stack([c % Wv, c // Wv], 1).astype(np.float64); closed = chain[0] == chain[-1]
        if len(p) > 3:
            for _ in range(3):
                q = p.copy(); q[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
                if closed and pos[chain[0]][1] == 2: q[0] = q[-1] = (p[-2] + 2 * p[0] + p[1]) / 4
                p = q
        p = simplify(p, 0.32)
        if closed and len(p) < 4: p = np.stack([c % Wv, c // Wv], 1).astype(np.float64)
        npt += len(p); out.write(struct.pack('<hhi', l, r, len(p)) + (p / PPD).astype('<f4').tobytes())
log('points', npt)
with open(ROOT + '/data/map/rivers.bin', 'wb') as out:
    out.write(struct.pack('<i', len(rivers)))
    for sr, q in rivers: q = simplify(np.array(q), 0.4) / PPD; out.write(struct.pack('<ii', int(sr), len(q)) + q.astype('<f4').tobytes())
np.savez_compressed(ROOT + '/.cache/map_stage.npz', cen=cen, km=km, region_of=np.array([-1] + region_of[1:]), hgt=(hgt * 1000).astype(np.int16), label4=L[::4, ::4])
import pickle
pickle.dump(dict(adj=dict(adj), regions=regions, areas=areas, seas=seas, cities=cities, W=W, H=H, PPD=PPD, YT=YT, N=N), open(ROOT + '/.cache/map_stage.pkl', 'wb'))
np.save(ROOT + '/.cache/label.npy', L); np.save(ROOT + '/.cache/river.npy', river); np.save(ROOT + '/.cache/des.npy', des); np.save(ROOT + '/.cache/wet.npy', wetm)
log('done')
