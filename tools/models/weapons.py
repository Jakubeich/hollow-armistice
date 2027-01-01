"""Pictures of weapons: blender -b --factory-startup -P weapons.py -- <what,...|all> [folder]"""
import sys, os, json, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, solid, machines as mc
OUT = os.path.join(kit.ROOT, 'src/Client/assets/renders/weapons'); S = (528, 220); SS = (720, 216)
SCENES = {'rifle': (mc.rifle, 80, 14), 'gun': (mc.field_gun, 58, 14), 'flak': (mc.flak_gun, 58, 12), 'truck': (mc.truck, 58, 14), 'train': (mc.locomotive, 62, 10)}
for k in mc.PL: SCENES[k] = (lambda k=k: mc.plane(k), 42, 20)
SCENES |= {'light': (lambda: mc.tank('light_tank', 'cannon_s2', 'turret_1'), 56, 14), 'medium': (lambda: mc.tank('medium_tank', 'cannon_m2', 'turret_2'), 56, 14), 'heavy': (lambda: mc.tank('heavy_tank', 'hv_l', 'turret_3'), 56, 14)}
for k in mc.SH: SCENES['ship_' + k] = (lambda k=k: mc.ship(k, True), 66, 9)
def combos():
    parts = json.load(open(os.path.join(kit.ROOT, 'data/rules/parts.json'))); return parts
if __name__ == '__main__':
    a = kit.args(); out = a[1] if len(a) > 1 else OUT; names = list(SCENES) if a[0] == 'all' else a[0].split(',')
    if a[0] == 'tanks':
        for f in mc.SIZE:
            for t in ('turret_1', 'turret_2', 'turret_3', 'casemate'):
                for g in mc.GUNS: SCENES[f't_{f}.{g}.{t}'] = (lambda f=f, g=g, t=t: mc.tank(f, g, t), 56, 14)
        i, k = next((map(int, x[5:].split('/')) for x in a if x.startswith('part=')), (0, 1)); names = [n for n in SCENES if n.startswith('t_')][i::k]; out = OUT
    for n in names:
        p = os.path.join(out, n + '.webp')
        if a[0] == 'tanks' and os.path.exists(p) and '--again' not in a: continue
        t = time.time(); f, az, el = SCENES[n]; kit.reset(samples=32); solid.FINE = mc.FINE = True; solid.GRAIN = 1.0; f(); solid.stage(SS if n.startswith('ship_') else S, p, az, el, floor=not n.startswith('ship_')); print('DONE', n, round(time.time() - t, 1), flush=True)
