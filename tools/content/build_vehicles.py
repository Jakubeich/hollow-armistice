"""Tanks and aircraft made of modules: chassis, airframes, modules and their names. Output data/rules/frames.json, data/rules/parts.json, tools/loc/vehicles.tsv.
Values are in tenths, reliability in permille; "share" values are permille of the sum. Weight and thrust decide whether an aircraft can fly."""
import json, os
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); loc = []
def T(k, cs, en): loc.append((k, cs, en))
def D(s): return {k: int(v) for k, v in (x.split(':') for x in s.split())} if s.strip() else {}
# id|kind|size|icon|tech|year|add|share|missions|frames|cs|en
FT = 'Superiority Defence Escort EscortSea'
P = f"""
mg_t|gun|1|rifle||0|Soft:60 Hard:5 Cost:10||||Kulomety|Machine guns
cannon_s1|gun|1|gun||0|Soft:80 Hard:60 Cost:30||||Malý kanon|Small cannon
cannon_s2|gun|1|gun|long_guns|0|Soft:95 Hard:95 Cost:45||||Malý kanon s delší hlavní|Improved small cannon
howitzer_s|howitzer|1|gun||0|Soft:130 Hard:15 Cost:35||||Kanon přímé podpory|Close support gun
cannon_m1|gun|2|gun||0|Soft:160 Hard:110 Cost:50||||Střední kanon|Medium cannon
cannon_m2|gun|2|gun|medium_tank_2|0|Soft:180 Hard:160 Cost:65||||Střední kanon, lepší náboj|Improved medium cannon
hv_m1|gun|2|target|medium_tank_2|0|Soft:130 Hard:210 Cost:75||||Protitankový kanon I|High-velocity cannon I
hv_m2|gun|2|target|medium_tank_3|0|Soft:145 Hard:300 Cost:95||||Protitankový kanon II|High-velocity cannon II
howitzer_m|howitzer|2|gun||0|Soft:250 Hard:30 Cost:60||||Střední houfnice|Medium howitzer
rocket_m|howitzer|2|fire|rocket_guns|0|Soft:380 Hard:10 Defence:-20 Cost:90||||Raketomet|Rocket launcher
cannon_l1|gun|3|gun||0|Soft:210 Hard:260 Cost:100||||Těžký kanon|Heavy cannon
hv_l|gun|3|target|heavy_tank_2|0|Soft:190 Hard:400 Cost:130||||Protitankový kanon III|High-velocity cannon III
howitzer_l|howitzer|3|gun||0|Soft:380 Hard:50 Cost:110||||Těžká houfnice|Heavy howitzer
howitzer_x|howitzer|4|gun|heavy_tank_2|0|Soft:600 Hard:70 Reliability:-100 Cost:200||||Velmi těžká houfnice|Super-heavy howitzer
flak_s|flak|1|flak||0|Soft:70 Hard:40 Flak:120 Cost:35||||Lehký protiletadlový kanon|Light anti-air gun
flak_m|flak|2|flak|dual_guns|0|Soft:90 Hard:80 Flak:210 Cost:70||||Střední protiletadlový kanon|Medium anti-air gun
flak_l|flak|3|flak|heavy_guns|0|Soft:150 Hard:200 Flak:300 Cost:120||||Těžký protiletadlový kanon|Heavy anti-air gun
turret_1|turret|1|tank||0|Break:40 Cost:10||||Věž pro jednoho muže|One-man turret
turret_2|turret|2|tank||0|Break:80 Cost:20||||Věž pro dva muže|Two-man turret
turret_3|turret|3|tank|medium_armour|0|Break:140 Cost:35||||Věž pro tři muže|Three-man turret
casemate|turret|9|fort||0|Break:20 Defence:60 Reliability:50 Cost:10|Armour:50|||Pevná nástavba|Fixed superstructure
bogie|suspension|0|gear||0|Reliability:30||||Podvozek s vozíky|Bogie suspension
christie|suspension|0|fast||0||Speed:180 Cost:40|||Christieho podvozek|Christie suspension
torsion|suspension|0|gear||1940|Reliability:60|Speed:50 Cost:60|||Torzní tyče|Torsion bars
interleaved|suspension|0|gear||1942|Break:50 Reliability:-80|Speed:80 Cost:90|||Překládaná kola|Interleaved wheels
half_track|suspension|0|truck||0|Reliability:-40|Speed:60 Cost:-120 Armour:-100||light_tank|Polopás|Half-track
wheeled|suspension|0|truck||0|Break:-20 Reliability:-30|Speed:120 Cost:-180 Armour:-150||light_tank|Kola|Wheeled
riveted|armour_kind|0|wall||0|||||Nýtovaný pancíř|Riveted armour
welded|armour_kind|0|wall||1939||Armour:150 Cost:50|||Svařovaný pancíř|Welded armour
cast|armour_kind|0|wall||1941||Armour:300 Cost:130|||Litý pancíř|Cast armour
gasoline|engine_t|0|drop||0|||||Benzínový motor|Gasoline engine
diesel|engine_t|0|drop||0|Reliability:60|Speed:-60 Fuel:-250|||Naftový motor|Diesel engine
hybrid|engine_t|0|bolt||1942|Break:30 Defence:20 Reliability:-120|Cost:120|||Benzín-elektrický pohon|Petrol-electric drive
turbine|engine_t|0|fire|jet_fighters|0|Reliability:-60|Speed:200 Fuel:700|||Plynová turbína|Gas turbine
radio_1|special_t|0|radio|field_radio|0|Break:30 Defence:20 Cost:5||||Vysílačka|Radio
radio_2|special_t|0|radio|army_networks|0|Break:60 Defence:40 Cost:10||||Vysílačka spojovací sítě|Improved radio
second_gun|special_t|0|rifle||0|Soft:35 Break:15 Reliability:-40 Cost:15||||Druhá věž|Secondary turret
smoke|special_t|0|cloud||1940|Defence:40 Cost:5||||Dýmovnice|Smoke launchers
more_ammo|special_t|0|shell||0|Break:35 Reliability:-20 Cost:8|Soft:40|||Větší zásoba munice|Extra ammunition
wet_ammo|special_t|0|drop||1943|Reliability:60|Cost:40|||Mokrý muniční sklad|Wet ammunition storage
sloped|special_t|0|wall||1940||Armour:200 Cost:60|||Skloněný pancíř|Sloped armour
swim|special_t|0|wave||1942|Swim:1000 Reliability:-60|Cost:60|||Plovací pohon|Amphibious drive
easy|special_t|0|wrench||0|Reliability:120|Speed:-20 Cost:50|||Snadná údržba|Easy maintenance
mg_l2|wgun|0|rifle||0|Weight:10 AirAttack:60 Cost:10|||||2× lehký kulomet|2× light machine gun
mg_l4|wgun|0|rifle||0|Weight:20 AirAttack:105 Cost:20|||||4× lehký kulomet|4× light machine gun
mg_h2|wgun|0|rifle|metal_fighters|0|Weight:20 AirAttack:90 Cost:18|||||2× těžký kulomet|2× heavy machine gun
mg_h4|wgun|0|rifle|fighter_2|0|Weight:40 AirAttack:150 Cost:36|||||4× těžký kulomet|4× heavy machine gun
cannon_a1|wgun|0|gun|fighter_2|0|Weight:30 AirAttack:125 Agility:-15 Cost:30|||||Letecký kanon|Aircraft cannon
cannon_a2|wgun|0|gun|fighter_3|0|Weight:50 AirAttack:210 Agility:-25 Cost:55|||||2× letecký kanon|2× aircraft cannon
bomb_locks|bomb|0|bomb||0|Weight:20 Ground:90 Naval:20 Bombing:10 Cost:8||GroundSupport LogisticsStrike PortStrike NavalPatrol||Závěsy na pumy|Bomb locks
bay_s|bomb|0|bomb||0|Weight:40 Ground:160 Bombing:40 Cost:25||GroundSupport Interdiction LogisticsStrike||Malá pumovnice|Small bomb bay
buster|bomb|0|target|long_guns|0|Weight:50 Ground:230 Agility:-30 Cost:45||GroundSupport||Protitankový kanon v letadle|Tank buster gun
rails|bomb|0|fire|rocketry|0|Weight:20 Ground:130 Naval:30 Cost:15||GroundSupport LogisticsStrike NavalPatrol||Kolejnice pro rakety|Rocket rails
bay_m|bay|0|bomb||0|Weight:60 Ground:120 Bombing:160 Cost:50||GroundSupport Interdiction LogisticsStrike StrategicBombing||Střední pumovnice|Medium bomb bay
bay_l|bay_l|0|bomb||0|Weight:100 Ground:60 Bombing:420 Cost:110||StrategicBombing LogisticsStrike PortStrike||Velká pumovnice|Large bomb bay
torpedo_a|torpedo_a|0|torpedo||0|Weight:40 Naval:200 Cost:30||NavalPatrol PortStrike EscortSea||Závěs na torpédo|Torpedo mounting
missile|torpedo_a|0|torpedo|rocketry|1943|Weight:50 Naval:330 Cost:60||NavalPatrol PortStrike EscortSea||Řízená střela|Guided missile
cargo_1|cargo|0|crate||0|Weight:60 Cargo:100 Cost:20||Airlift SupplyDrop||Nákladový prostor|Cargo hold
cargo_2|cargo|0|crate|air_transport|0|Weight:80 Cargo:150 Cost:35||Airlift SupplyDrop||Velký nákladový prostor|Large cargo hold
camera_1|camera|0|eye||0|Weight:10 Scout:100 Cost:10||Recon||Fotokamera|Camera
camera_2|camera|0|eye|observation_planes|0|Weight:15 Scout:170 Cost:20||Recon||Soustava fotokamer|Camera set
turret_a1|wturret|0|flak||0|Weight:20 AirDefence:50 AirAttack:20 Agility:-15 Cost:12||||Obranné střeliště|Defensive turret
turret_a2|wturret|0|flak|heavy_bombers|0|Weight:40 AirDefence:100 AirAttack:45 Agility:-25 Cost:25||||Těžké obranné střeliště|Heavy defensive turret
engine_1|engine_a|0|gear||0|Thrust:100 Cost:40||||Motor I|Engine I
engine_2|engine_a|0|gear|metal_fighters|0|Thrust:135 Speed:300 Cost:55||||Motor II|Engine II
engine_3|engine_a|0|gear|fighter_2|0|Thrust:175 Speed:700 Cost:75||||Motor III|Engine III
engine_4|engine_a|0|gear|fighter_3|0|Thrust:220 Speed:1100 Cost:100||||Motor IV|Engine IV
jet|engine_a|0|fire|jet_fighters|0|Thrust:320 Speed:2600 Cost:160|Fuel:600 Range:-250|||Proudový motor|Jet engine
plate_a|special_a|0|shield||0|Weight:20 AirDefence:70 Cost:10||||Pancéřové pláty|Armour plates
self_seal|special_a|0|drop||0|Weight:20 AirDefence:50 Reliability:30 Cost:15||||Samosvorné nádrže|Self-sealing tanks
drop_tank|special_a|0|drop||0|Weight:10 Agility:-10 Cost:5|Range:200||light_fighter close_support naval_bomber scout|Přídavné nádrže|Drop tanks
tanks_a|special_a|0|drop||0|Weight:20 Cost:8|Range:150|||Větší nádrže|Extra fuel tanks
brakes|special_a|0|down||0|Weight:10 Cost:6|Ground:150 Naval:150||close_support tactical naval_bomber naval_medium light_fighter heavy_fighter|Střemhlavé brzdy|Dive brakes
nav_1|special_a|0|radio|radio_ranging|0|Weight:10 Night:150 Cost:8|Bombing:50|||Rádiová navigace I|Radio navigation I
nav_2|special_a|0|radio|warning_chain|0|Weight:15 Night:250 Cost:14|Bombing:120|||Rádiová navigace II|Radio navigation II
radar_g|special_a|0|radar|centimetric_radar|0|Weight:20 Scout:60 Cost:20|Naval:250|||Radar země–moře|Air-ground radar
radar_a|special_a|0|radar|warning_chain|0|Weight:20 Night:300 Cost:20|AirAttack:50|||Radar vzduch–vzduch|Air-air radar
sight_1|special_a|0|target||1938|Weight:10 Cost:8|Bombing:150 Ground:50|||Pumový zaměřovač I|Bomb sight I
sight_2|special_a|0|target|bomb_sights|0|Weight:15 Cost:15|Bombing:300 Ground:100|||Pumový zaměřovač II|Bomb sight II
plain|special_a|0|crate||0|Weight:10 Reliability:-60|Cost:-120|||Náhradní materiály|Non-strategic materials
"""
icons = set(); parts = []
for l in P.strip().split('\n'):
    f = [x.strip() for x in l.split('|')]
    if len(f) == 13: f.pop(8)                      # weapons write an empty mission list twice
    assert len(f) == 12, l
    i, kind, size, icon, tech, year, add, share, mis, frames, cs, en = f
    if kind == 'wgun': mis = FT
    d = dict(id=i, kind=kind, icon=icon); icons.add(icon)
    if int(size): d['size'] = int(size)
    if tech: d['tech'] = tech
    if int(year): d['year'] = int(year)
    if add: d['add'] = D(add)
    if share: d['share'] = D(share)
    if mis: d['missions'] = mis.split()
    if frames: d['frames'] = frames.split()
    parts.append(d); T('part.' + i, cs, en)
def S(name, kinds, tech='', fixed=False): d = dict(name=name, kinds=kinds.split()); d.update({'tech': tech} if tech else {}); d.update({'fixed': True} if fixed else {}); return d
TANK = [S('main_gun', 'gun howitzer flak', fixed=True), S('turret', 'turret', fixed=True), S('special', 'special_t'), S('special', 'special_t'), S('special', 'special_t', 'medium_armour'), S('special', 'special_t', 'medium_tank_2'), S('suspension', 'suspension', fixed=True), S('armour_kind', 'armour_kind', fixed=True), S('engine', 'engine_t', fixed=True)]
def fit(gun, turret): return [gun, turret, '', '', '', '', 'bogie', 'riveted', 'gasoline']
frames = [
 dict(id='light_tank', good='LightTanks', gun=1, armour=3, engine=3, base=D('Armour:60 Break:60 Defence:40 Speed:460 Reliability:950 Fuel:60 Cost:60'), slots=TANK, fits=[fit('cannon_s1', 'turret_2'), fit('cannon_m1', 'casemate'), fit('howitzer_m', 'casemate'), fit('flak_s', 'turret_2')]),
 dict(id='medium_tank', good='MediumTanks', gun=2, armour=5, engine=5, base=D('Armour:100 Break:140 Defence:60 Speed:420 Reliability:930 Fuel:110 Cost:110'), slots=TANK, fits=[fit('cannon_m1', 'turret_2'), fit('cannon_l1', 'casemate'), fit('howitzer_m', 'casemate'), fit('flak_s', 'turret_2')]),
 dict(id='heavy_tank', good='HeavyTanks', gun=3, armour=9, engine=6, base=D('Armour:180 Break:220 Defence:90 Speed:330 Reliability:900 Fuel:180 Cost:230'), slots=TANK, fits=[fit('cannon_l1', 'turret_3'), fit('cannon_l1', 'casemate'), fit('howitzer_l', 'casemate'), fit('flak_s', 'turret_3')]),
]
def plane(i, good, role, engines, base, weapons, special, std, tech='', mis=''):
    sl = [S('weapon' if n else 'primary', k, t, n == 0) for n, (k, t) in enumerate(weapons)] + [S('engine', 'engine_a', fixed=True)] + [S('special', 'special_a camera', t) for t in special]
    f = dict(id=i, good=good, role=role, plane=True, engines=engines, base=D(base), slots=sl, fits=[std.split(',')]); assert len(f['fits'][0]) == len(sl), i
    if tech: f['tech'] = tech
    if mis: f['missions'] = mis.split()
    frames.append(f)
ALL = 'wgun bomb'
plane('light_fighter', 'Fighters', 0, 1, 'Weight:40 AirDefence:100 Agility:400 Speed:3500 Range:7500 Reliability:850 Fuel:40 Cost:180', [('wgun', ''), (ALL, ''), (ALL, 'fighter_2')], ['', '', 'fighter_2'], 'mg_l4,mg_l2,,engine_1,,,')
plane('heavy_fighter', 'Fighters', 1, 2, 'Weight:80 AirDefence:190 Agility:220 Speed:3400 Range:14000 Reliability:830 Fuel:90 Cost:340', [('wgun', ''), ('wgun bomb wturret', ''), ('wgun bomb wturret', ''), ('wgun bomb', 'fighter_2')], ['', '', '', 'fighter_2'], 'mg_l4,mg_l4,turret_a1,,engine_1,,,,', 'metal_fighters')
plane('tactical', 'Bombers', 0, 2, 'Weight:80 AirDefence:180 Agility:200 Speed:3200 Range:17000 Reliability:830 Fuel:90 Cost:340', [('bay bomb', ''), ('bay bomb wgun wturret', ''), ('bomb wgun wturret', ''), ('wgun wturret', 'fast_bombers')], ['', '', '', 'heavy_bombers'], 'bay_m,bomb_locks,turret_a1,,engine_1,,,,', '', 'NavalPatrol')
plane('close_support', 'Bombers', 1, 1, 'Weight:40 AirDefence:110 Agility:300 Speed:3000 Range:8500 Reliability:860 Fuel:42 Cost:190', [('bomb', ''), (ALL, ''), (ALL, 'fast_bombers')], ['', '', 'heavy_bombers'], 'bay_s,mg_l2,,engine_1,,,')
plane('strategic', 'Bombers', 2, 4, 'Weight:180 AirDefence:320 Agility:80 Speed:2900 Range:30000 Reliability:800 Fuel:190 Cost:640', [('bay_l bay', ''), ('bay wturret wgun', ''), ('wturret wgun', ''), ('wturret wgun', '')], ['', '', '', 'bomb_sights'], 'bay_l,turret_a1,turret_a1,turret_a1,engine_1,,,,', 'heavy_bombers')
plane('naval_bomber', 'NavalPlanes', 0, 1, 'Weight:30 AirDefence:100 Agility:280 Speed:2900 Range:11000 Reliability:840 Fuel:44 Cost:200', [('torpedo_a bomb', ''), ('bomb wgun', ''), (ALL, 'torpedo_planes')], ['', '', 'torpedo_planes'], 'torpedo_a,bomb_locks,,engine_1,camera_1,,', '', 'EscortSea')
plane('naval_medium', 'NavalPlanes', 1, 2, 'Weight:80 AirDefence:180 Agility:190 Speed:3000 Range:19000 Reliability:820 Fuel:90 Cost:340', [('torpedo_a bomb', ''), ('torpedo_a bomb wgun wturret', ''), ('wgun wturret', ''), ('wgun wturret', 'torpedo_planes')], ['', '', '', 'torpedo_planes'], 'torpedo_a,torpedo_a,turret_a1,,engine_1,camera_1,,,', 'torpedo_planes', 'EscortSea')
plane('transport', 'TransportPlanes', 0, 2, 'Weight:80 AirDefence:140 Agility:120 Speed:2700 Range:20000 Reliability:880 Fuel:90 Cost:300', [('cargo', ''), ('cargo wturret wgun', '')], ['', '', 'air_transport'], 'cargo_1,,engine_1,,,')
plane('large_transport', 'TransportPlanes', 1, 4, 'Weight:180 AirDefence:260 Agility:60 Speed:2700 Range:32000 Reliability:840 Fuel:190 Cost:560', [('cargo', ''), ('cargo', ''), ('cargo wturret wgun', '')], ['', '', 'air_transport'], 'cargo_1,cargo_1,,engine_1,,,', 'heavy_bombers')
plane('scout', 'ReconPlanes', 0, 1, 'Weight:40 AirDefence:90 Agility:320 Speed:3000 Range:16000 Reliability:870 Fuel:38 Cost:170', [('camera', ''), (ALL, '')], ['', '', 'observation_planes'], 'camera_1,,engine_1,,,', '', 'NavalPatrol EscortSea')
plane('long_scout', 'ReconPlanes', 1, 2, 'Weight:80 AirDefence:170 Agility:190 Speed:3100 Range:26000 Reliability:840 Fuel:88 Cost:310', [('camera', ''), ('camera wgun wturret bomb', ''), ('wgun wturret', '')], ['', '', 'observation_planes'], 'camera_1,,turret_a1,engine_1,,,', 'observation_planes', 'NavalPatrol EscortSea')
known = {p['id'] for p in parts}; techs = {t['id'] for t in json.load(open(os.path.join(root, 'data/rules/techs.json')))}
for p in parts: assert p.get('tech', '') in techs | {''}, p
for f in frames:
    for g in f['fits']: assert all(x == '' or x in known for x in g), f['id']
for n, d in (('parts', parts), ('frames', frames)): json.dump(d, open(os.path.join(root, f'data/rules/{n}.json'), 'w'), ensure_ascii=False, indent=1)
for l in '''light_tank|Lehký podvozek|Light chassis
medium_tank|Střední podvozek|Medium chassis
heavy_tank|Těžký podvozek|Heavy chassis
light_fighter|Stíhací letoun|Fighter
heavy_fighter|Těžký stíhač|Heavy fighter
tactical|Taktický bombardér|Tactical bomber
close_support|Bitevní letoun|Close air support
strategic|Strategický bombardér|Strategic bomber
naval_bomber|Námořní bombardér|Naval bomber
naval_medium|Dvoumotorový námořní bombardér|Medium naval bomber
transport|Dopravní letoun|Transport plane
large_transport|Velký dopravní letoun|Large transport plane
scout|Průzkumný letoun|Scout plane
long_scout|Dálkový průzkumný letoun|Long-range scout plane'''.split('\n'): i, cs, en = l.split('|'); T('frame.' + i, cs, en)
for l in '''Soft|Účinek na živou sílu|Soft attack
Hard|Průraznost|Piercing
Armour|Pancíř|Armour
Break|Průlom|Breakthrough
Defence|Obrana|Defence
Flak|Protiletadlová palba|Anti-air attack
Swim|Plavba|Amphibious
Speed|Nejvyšší rychlost|Maximum speed
Reliability|Spolehlivost|Reliability
Fuel|Spotřeba paliva|Fuel usage
Cost|Výrobní cena|Production cost
Range|Dolet|Range
AirAttack|Útok ve vzduchu|Air attack
AirDefence|Odolnost|Air defence
Agility|Obratnost|Agility
Ground|Útok na zem|Ground attack
Naval|Útok na lodě|Naval attack
Bombing|Bombardování|Strategic bombing
Scout|Průzkum|Reconnaissance
Cargo|Náklad|Cargo
Night|Létání v noci|Night flying
Weight|Hmotnost|Weight
Thrust|Tah motorů|Thrust'''.split('\n'): i, cs, en = l.split('|'); T('val.' + i, cs, en)
open(os.path.join(root, 'tools/loc/vehicles.tsv'), 'w').write(''.join(f'{k}\t{c}\t{e}\n' for k, c, e in loc))
print(len(parts), 'parts', len(frames), 'frames', sorted(icons))
