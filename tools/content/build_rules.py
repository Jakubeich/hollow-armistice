#!/usr/bin/env python3
"""Writes data/rules/*.json and the localisation rows of the rules from compact tables. Names: cs|en."""
import json, os
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); OUT = ROOT + '/data/rules/'; loc = []
def T(k, cs, en): loc.append(f'{k}\t{cs}\t{en}')
def dump(n, o):
    # balance.json is tuned by hand after long runs; the table here only fills in values it does not have
    if n == 'balance' and os.path.exists(OUT + n + '.json'):
        old = json.load(open(OUT + n + '.json')); o['values'] = {**o['values'], **old['values']}; o = {**o, **{k: v for k, v in old.items() if k != 'values'}}
    json.dump(o, open(OUT + n + '.json', 'w'), ensure_ascii=False, indent=1)
def mods(s): return {k: int(v) for k, v in (p.split(':') for p in s.split())} if s else {}
# ---- goods: id|weight|price|equipment|cs|en|unit cs|unit en
G = """Food|1|20|0|Potraviny|Food
Coal|1|10|0|Uhlí|Coal
Iron|1|14|0|Železná ruda|Iron ore
Steel|1|40|0|Ocel|Steel
Oil|1|24|0|Ropa|Oil
Fuel|1|40|0|Palivo|Fuel
Aluminium|1|70|0|Hliník|Aluminium
Copper|1|50|0|Měď|Copper
Rubber|1|60|0|Kaučuk|Rubber
Timber|1|10|0|Dřevo|Timber
Materials|1|24|0|Stavební materiál|Construction materials
Components|1|60|0|Průmyslové součástky|Industrial components
Consumer|1|50|0|Spotřební zboží|Consumer goods
SpareParts|1|50|0|Náhradní díly|Spare parts
Uniforms|1|30|0|Vojenská výstroj|Uniforms and kit
Munitions|1|40|0|Munice|Ammunition
SmallArms|1|24|1|Pěchotní výzbroj|Infantry arms
Support|1|40|1|Podpůrné, spojovací a zdravotnické vybavení|Support, signals and medical equipment
Trucks|1|50|1|Nákladní automobily|Trucks
Artillery|2|100|1|Dělostřelecká technika|Artillery
AntiAir|2|110|1|Protivzdušná technika|Anti-aircraft guns
LightTanks|2|150|1|Lehké tanky a obrněné automobily|Light tanks and armoured cars
MediumTanks|3|260|1|Střední tanky|Medium tanks
HeavyTanks|4|480|1|Těžké tanky|Heavy tanks
Fighters|1|300|1|Stíhací letadla|Fighters
Bombers|2|560|1|Bombardovací letadla|Bombers
TransportPlanes|2|400|1|Dopravní letadla|Transport aircraft
NavalPlanes|1|420|1|Námořní letadla|Naval aircraft
ReconPlanes|1|260|1|Průzkumná letadla|Reconnaissance aircraft
Trains|4|600|1|Lokomotivy a vagony|Locomotives and wagons"""
goods = []
for l in G.split('\n'):
    i, w, p, e, cs, en = l.split('|'); goods.append(dict(id=i, weight=int(w), price=int(p), equipment=e == '1')); T('good.' + i, cs, en)
dump('goods', goods)
# ---- buildings: id|group|work|max|materials|steel|components|workers(thousands per level)|energy|upkeep|cs|en
B = """CivilFactory|industry|3600|40|14|6|4|12|3|3|Civilní továrna|Civilian factory
Engineering|industry|4200|30|14|10|6|12|4|3|Strojírenský závod|Engineering works
ArmsFactory|industry|4200|40|14|10|6|12|4|3|Vojenská továrna|Arms factory
VehiclePlant|industry|4600|25|14|12|8|12|4|3|Automobilový závod|Vehicle plant
AircraftPlant|industry|4600|25|14|8|10|12|4|3|Letecký závod|Aircraft plant
Shipyard|industry|5200|20|20|20|6|14|3|3|Loděnice|Shipyard
Steelworks|industry|4800|25|18|14|4|12|6|3|Huť|Steelworks
Refinery|industry|4800|15|16|14|8|6|4|3|Rafinerie|Refinery
Mine|industry|3000|20|10|6|3|10|2|2|Důl|Mine
PowerPlant|industry|4200|25|16|10|8|3|0|2|Elektrárna|Power station
Agriculture|industry|2000|10|10|2|2|0|0|1|Zemědělské objekty|Farm buildings
Research|state|4800|10|14|4|10|3|2|4|Výzkumné centrum|Research centre
University|state|4400|6|18|4|4|2|1|3|Univerzita|University
Hospital|state|2600|10|12|3|4|3|1|3|Nemocnice|Hospital
Barracks|military|1800|10|10|2|1|1|0|1|Kasárna|Barracks
Airfield|military|2400|10|14|4|2|1|1|2|Letiště|Airfield
Port|transport|4000|10|20|12|4|3|1|2|Přístav|Port
Railway|transport|3000|10|16|14|2|2|0|2|Železniční trať|Railway
Road|transport|2000|10|16|2|1|1|0|1|Silnice|Roads
Warehouse|transport|1600|10|10|3|1|1|0|1|Sklad|Warehouse
LogisticsHub|transport|2600|5|12|6|4|2|1|2|Logistické centrum|Logistics hub
Fort|military|2200|10|18|8|1|0|0|1|Pozemní opevnění|Land fortifications
CoastalFort|military|2400|10|18|10|1|0|0|1|Pobřežní obrana|Coastal defences
AntiAirDefence|military|2000|10|6|8|4|1|0|1|Protivzdušná obrana|Air defences
Radar|military|3000|5|6|4|12|1|1|2|Radar a pozorovací stanice|Radar and observation posts
NavalBase|military|4200|10|18|14|5|3|1|2|Námořní základna|Naval base
ArmyBase|military|2400|10|12|5|2|1|0|2|Vojenská základna|Army base
TrainingCentre|military|2400|5|10|3|2|1|0|2|Výcvikové centrum|Training centre
Bridge|transport|2200|5|14|12|2|0|0|1|Mosty|Bridges"""
bl = []
for l in B.split('\n'):
    i, g, w, m, a, b, c, wk, en_, up, cs, en = l.split('|'); bl.append(dict(id=i, group=g, work=int(w), max=int(m), materials=int(a), steel=int(b), components=int(c), workers=int(wk), energy=int(en_), upkeep=int(up))); T('bld.' + i, cs, en)
dump('buildings', bl)
# ---- products: id|good|plant|work|inputs milli per unit|tech|family|ship|batch
P = """consumer|Consumer|CivilFactory|36|Timber:150 Coal:100||civil||
materials|Materials|CivilFactory|20|Timber:350 Coal:150||civil||
uniforms|Uniforms|CivilFactory|20|Rubber:30 Timber:50||civil||
components|Components|Engineering|24|Steel:450 Copper:120||engineering||
spares|SpareParts|Engineering|20|Steel:350||engineering||
trains|Trains|Engineering|520|Steel:6000 Components:2000 Copper:300||rail||
munitions|Munitions|ArmsFactory|10|Steel:250 Copper:100 Coal:100||munitions||
small_arms|SmallArms|ArmsFactory|12|Steel:120 Timber:60||arms||
support|Support|ArmsFactory|16|Steel:100 Components:120||arms||
artillery|Artillery|ArmsFactory|42|Steel:600 Components:60||guns||
anti_air|AntiAir|ArmsFactory|46|Steel:600 Components:120||guns||
trucks|Trucks|VehiclePlant|15|Steel:180 Rubber:80 Components:50||vehicles||
light_tanks|LightTanks|VehiclePlant|60|Steel:900 Rubber:60 Components:160|||tanks||
medium_tanks|MediumTanks|VehiclePlant|100|Steel:1700 Rubber:80 Components:300|medium_armour|tanks||
heavy_tanks|HeavyTanks|VehiclePlant|190|Steel:3400 Rubber:120 Components:520|heavy_armour|tanks||
fighters|Fighters|AircraftPlant|110|Aluminium:450 Rubber:60 Components:350|||small_air||
bombers|Bombers|AircraftPlant|220|Aluminium:1000 Rubber:120 Components:700|||large_air||
transport_planes|TransportPlanes|AircraftPlant|160|Aluminium:800 Rubber:120 Components:400|||large_air||
naval_planes|NavalPlanes|AircraftPlant|150|Aluminium:650 Rubber:80 Components:480|naval_aviation|small_air||
recon_planes|ReconPlanes|AircraftPlant|100|Aluminium:400 Rubber:60 Components:350|||small_air||
merchant|Count|Shipyard|900|Steel:9000 Components:1200|||ships|Transport|
escort|Count|Shipyard|1500|Steel:9000 Components:3000|||ships|Escort|
destroyer|Count|Shipyard|2600|Steel:16000 Components:5000|||ships|Destroyer|
submarine|Count|Shipyard|2200|Steel:12000 Components:5000|||ships|Submarine|
light_cruiser|Count|Shipyard|7000|Steel:50000 Components:12000|||ships|LightCruiser|
heavy_cruiser|Count|Shipyard|11000|Steel:85000 Components:18000|||ships|HeavyCruiser|
battleship|Count|Shipyard|26000|Steel:220000 Components:34000|||ships|Battleship|
carrier|Count|Shipyard|22000|Steel:160000 Components:40000 Aluminium:8000|carrier_aviation|ships|Carrier|"""
PN = dict(consumer='Spotřební zboží|Consumer goods', materials='Stavební materiál|Construction materials', uniforms='Vojenská výstroj|Uniforms and kit', components='Průmyslové součástky|Industrial components', spares='Náhradní díly|Spare parts', trains='Lokomotivy a vagony|Locomotives and wagons', munitions='Munice|Ammunition', small_arms='Pěchotní výzbroj|Infantry arms', support='Podpůrné vybavení|Support equipment', artillery='Děla|Artillery', anti_air='Protiletadlová děla|Anti-aircraft guns', trucks='Nákladní automobily|Trucks', light_tanks='Lehké tanky|Light tanks', medium_tanks='Střední tanky|Medium tanks', heavy_tanks='Těžké tanky|Heavy tanks', fighters='Stíhačky|Fighters', bombers='Bombardéry|Bombers', transport_planes='Dopravní letadla|Transport aircraft', naval_planes='Námořní letadla|Naval aircraft', recon_planes='Průzkumná letadla|Reconnaissance aircraft', merchant='Obchodní loď|Merchant ship', escort='Doprovodná loď|Escort', destroyer='Torpédoborec|Destroyer', submarine='Ponorka|Submarine', light_cruiser='Lehký křižník|Light cruiser', heavy_cruiser='Těžký křižník|Heavy cruiser', battleship='Bitevní loď|Battleship', carrier='Letadlová loď|Aircraft carrier')
pr = []
for l in P.split('\n'):
    f = l.split('|'); i, g, pl, w, inp = f[:5]; rest = [x for x in f[5:]]
    known = ('civil', 'engineering', 'rail', 'munitions', 'arms', 'guns', 'vehicles', 'tanks', 'small_air', 'large_air', 'ships'); fam = next(x for x in rest if x in known); tech = rest[0] if rest[0] not in known else ''; ship = rest[rest.index(fam) + 1] if rest.index(fam) + 1 < len(rest) else ''
    d = dict(id=i, good=g, plant=pl, work=int(w), inputs=mods(inp), tech=tech, family=fam)
    if ship: d['ship'] = ship
    pr.append(d); cs, en = PN[i].split('|'); T('prod.' + i, cs, en)
dump('products', pr)
# ---- battalions: id|support|men|pressure|resist|armour|pierce|speed|supplies|fuel|munitions|recon|days|equipment|terrain|tech|cs|en
A = """Infantry|0|1000|10|12|0|2|4|20|0|20|1|60|SmallArms:10||Pěchota|Infantry
Motorized|0|900|11|12|1|2|10|24|25|22|2|75|SmallArms:10 Trucks:16||motorisation|Motorizovaná pěchota|Motorised infantry
Mechanized|0|850|14|15|3|4|12|28|40|28|2|90|SmallArms:10 Trucks:8 LightTanks:4||mechanisation|Mechanizovaná pěchota|Mechanised infantry
Cavalry|0|800|9|9|0|2|7|24|0|18|4|75|SmallArms:9||Jízda|Cavalry
Mountain|0|950|10|13|0|2|4|22|0|20|2|90|SmallArms:11|Mountains:300 Hills:150||Horská pěchota|Mountain infantry
Marine|0|950|12|12|0|3|4|24|0|24|2|100|SmallArms:12|Marsh:200|marines|Námořní pěchota|Marines
Airborne|0|700|12|11|0|3|4|22|0|24|2|120|SmallArms:12||airborne|Výsadkáři|Airborne infantry
LightArmour|0|500|15|7|4|4|14|26|55|26|4|90|LightTanks:12|Mountains:-500 Urban:-250 Forest:-250 Marsh:-400 Jungle:-400||Lehké tanky|Light armour
MediumArmour|0|550|26|12|8|9|12|32|80|36|2|110|MediumTanks:12|Mountains:-500 Urban:-250 Forest:-250 Marsh:-450 Jungle:-450|medium_armour|Střední tanky|Medium armour
HeavyArmour|0|600|34|20|13|13|7|44|120|46|1|120|HeavyTanks:10|Mountains:-600 Urban:-250 Forest:-300 Marsh:-550 Jungle:-550|heavy_armour|Těžké tanky|Heavy armour
Recon|1|400|4|3|1|1|12|10|10|6|8|60|SmallArms:3 Trucks:3||Průzkum|Reconnaissance
Engineer|1|500|3|6|0|2|6|14|4|10|1|70|SmallArms:4 Support:6|Urban:200 Marsh:150||Ženisté|Engineers
Artillery|1|600|13|5|0|3|6|14|4|40|0|80|Artillery:12 Trucks:2||Dělostřelectvo|Artillery
AntiAir|1|450|3|4|0|10|6|12|4|18|0|80|AntiAir:8 Trucks:2||Protivzdušná a protitanková obrana|Anti-air and anti-tank guns
Medical|1|350|0|1|0|0|8|8|4|0|0|60|Support:6 Trucks:3||Zdravotníci|Medical unit
Logistics|1|400|0|1|0|0|10|6|6|0|0|50|Trucks:12||Zásobovací kolona|Supply column
Signals|1|250|1|2|0|0|10|6|3|0|2|70|Support:7||Spojaři|Signals
Garrison|0|700|5|8|0|1|3|14|0|8|1|30|SmallArms:6||Posádka|Garrison troops
LightHunter|0|450|8|10|4|11|13|24|55|22|1|90|LightTanks:12|Mountains:-500 Urban:-250 Forest:-150 Marsh:-400 Jungle:-400||Lehké stíhače tanků|Light tank destroyers
MediumHunter|0|500|13|15|8|19|11|30|80|30|1|110|MediumTanks:12|Mountains:-500 Urban:-250 Forest:-150 Marsh:-450 Jungle:-450|medium_armour|Střední stíhače tanků|Medium tank destroyers
HeavyHunter|0|550|18|23|13|28|7|40|120|40|0|120|HeavyTanks:10|Mountains:-600 Urban:-250 Forest:-200 Marsh:-550 Jungle:-550|heavy_armour|Těžké stíhače tanků|Heavy tank destroyers
LightHowitzer|0|450|22|5|3|2|13|24|55|46|0|90|LightTanks:12|Mountains:-400 Forest:-150 Marsh:-400 Jungle:-400||Lehké samohybné dělostřelectvo|Light self-propelled artillery
MediumHowitzer|0|500|34|8|6|4|11|30|80|60|0|110|MediumTanks:12|Mountains:-400 Forest:-150 Marsh:-450 Jungle:-450|medium_armour|Střední samohybné dělostřelectvo|Medium self-propelled artillery
HeavyHowitzer|0|550|46|12|9|6|7|40|120|78|0|120|HeavyTanks:10|Mountains:-500 Forest:-200 Marsh:-550 Jungle:-550|heavy_armour|Těžké samohybné dělostřelectvo|Heavy self-propelled artillery
LightFlak|0|400|6|5|3|5|13|22|50|24|1|90|LightTanks:8|Mountains:-400 Forest:-150 Marsh:-400 Jungle:-400||Lehké samohybné PVO|Light self-propelled anti-air
MediumFlak|0|420|8|8|6|7|11|26|72|28|1|110|MediumTanks:8|Mountains:-400 Forest:-150 Marsh:-450 Jungle:-450|medium_armour|Střední samohybné PVO|Medium self-propelled anti-air
HeavyFlak|0|450|11|12|9|10|7|34|100|32|0|120|HeavyTanks:8|Mountains:-500 Forest:-200 Marsh:-550 Jungle:-550|heavy_armour|Těžké samohybné PVO|Heavy self-propelled anti-air"""
FLAK = dict(AntiAir=10, LightFlak=12, MediumFlak=18, HeavyFlak=24)
bt = []
for l in A.split('\n'):
    f = l.split('|'); i = f[0]; cs, en = f[-2:]; mid = f[13:-2]; n = list(map(int, f[1:13]))
    d = dict(id=i, support=n[0] == 1, men=n[1], pressure=n[2], resistance=n[3], armour=n[4], pierce=n[5], speed=n[6], supplies=n[7], fuel=n[8], munitions=n[9], recon=n[10], train_days=n[11], equipment=mods(f[13] if ':' in f[13] else f[12]))
    d['terrain_mod'] = mods(mid[1]) if len(mid) > 1 and ':' in mid[1] else {}; d['tech_id'] = mid[-1] if len(mid) > 1 and mid[-1] and ':' not in mid[-1] else ''
    if i in FLAK: d['flak'] = FLAK[i]
    bt.append(d); T('bat.' + i, cs, en)
dump('battalions', bt)
# ---- terrain: id|width (divisions)|cover|speed|attrition
TR = """Plains|4|1000|1000|0|Rovina|Plains
Forest|3|1150|700|0|Les|Forest
Hills|3|1200|750|0|Pahorkatina|Hills
Mountains|2|1400|450|10|Hory|Mountains
Pass|2|1400|500|10|Průsmyk|Mountain pass
Marsh|3|1200|450|8|Bažina|Marsh
Desert|4|1000|800|14|Poušť|Desert
Tundra|3|1050|600|12|Tundra|Tundra
Jungle|2|1250|400|14|Džungle|Jungle
Urban|3|1350|850|0|Město|City"""
dump('terrains', [dict(id=f[0], width=int(f[1]), cover=int(f[2]), speed=int(f[3]), attrition=int(f[4])) for f in (l.split('|') for l in TR.split('\n'))])
for l in TR.split('\n'): f = l.split('|'); T('ter.' + f[0], f[5], f[6])
# ---- ships
S = """Transport|300|0|0|0|1|0|11|9000|60|4|0|10|9|900|Transportní a obchodní lodě|Transports and merchantmen
Escort|500|8|4|30|6|0|18|5000|120|6|30|15|9|1500|Doprovodná plavidla|Escorts
Destroyer|900|18|26|26|10|0|34|4500|180|12|28|20|16|2600|Torpédoborce|Destroyers
LightCruiser|2400|52|16|8|22|0|32|6500|600|26|36|20|50|7000|Lehké křižníky|Light cruisers
HeavyCruiser|3600|84|10|0|26|0|32|7500|900|36|34|18|85|11000|Těžké křižníky|Heavy cruisers
Battleship|9000|190|0|0|40|0|27|7000|1600|70|32|8|220|26000|Bitevní lodě|Battleships
Carrier|5200|20|0|0|44|60|31|8000|1900|60|70|8|160|22000|Letadlové lodě|Aircraft carriers
Submarine|450|4|46|0|0|0|17|8000|55|4|14|85|12|2200|Ponorky|Submarines"""
sh = []
for l in S.split('\n'):
    f = l.split('|'); n = list(map(int, f[1:15])); sh.append(dict(zip(['class', 'hull', 'attack', 'torpedo', 'anti_sub', 'anti_air', 'planes', 'speed', 'range', 'crew', 'fuel', 'detection', 'stealth', 'steel', 'work'], [f[0]] + n))); T('ship.' + f[0], f[15], f[16])
dump('ships', sorted(sh, key=lambda s: ['Destroyer', 'Escort', 'LightCruiser', 'HeavyCruiser', 'Battleship', 'Carrier', 'Submarine', 'Transport'].index(s['class'])))
# ---- laws: kind|id|level|influence|days|min war support|war only|mods|support by bloc|money|cs|en|governments that may not
LW = """Conscription|volunteer|0|60|30|0|0|Recruit:10 Stability:20|Democratic:20 Socialist:15 Fascist:-20|0|Dobrovolná armáda|Volunteer army
Conscription|limited|1|80|45|100|0|Recruit:25|Democratic:5 Conservative:10 Fascist:5|0|Omezená branná povinnost|Limited conscription
Conscription|general|2|100|60|250|0|Recruit:50 Production:-20 Stability:-10|Conservative:15 Fascist:20 Communist:10 Socialist:-10|0|Všeobecná branná povinnost|General conscription
Conscription|extended|3|140|60|500|1|Recruit:90 Production:-60 Stability:-30 Training:-100|Fascist:20 Communist:10 Democratic:-15|0|Rozšířený odvod|Extended draft
Conscription|total|4|180|60|650|1|Recruit:140 Production:-140 Stability:-60 Training:-200|Fascist:15 Democratic:-30 Socialist:-20|0|Úplná mobilizace mužstva|Total levy
Economy|civilian|0|60|60|0|0|ConsumerNeed:150 ArmsOutput:-250 Construction:50 TaxIncome:30|Democratic:15 Agrarian:10|0|Mírové hospodářství|Peace economy
Economy|early|1|90|60|200|0|ConsumerNeed:50 ArmsOutput:-100|Conservative:10|0|Předběžná příprava průmyslu|Early industrial preparation
Economy|partial|2|120|75|350|0|ArmsOutput:0 Fuel:-50|Conservative:10 Fascist:15|0|Částečná mobilizace hospodářství|Partial economic mobilisation
Economy|war|3|150|90|500|0|ConsumerNeed:-150 ArmsOutput:150 Stability:-20 TaxIncome:-30|Fascist:15 Communist:10 Democratic:-10|0|Válečné hospodářství|War economy
Economy|total|4|200|90|700|1|ConsumerNeed:-300 ArmsOutput:250 Stability:-60 Production:50 TaxIncome:-60|Fascist:10 Communist:10 Democratic:-25 Agrarian:-15|0|Totální válečné hospodářství|Total war economy
Trade|closed|0|80|30|0|0|Production:-40 Research:-50|Fascist:15 Communist:15 Democratic:-15|0|Uzavřené hospodářství|Closed economy
Trade|limited|1|60|30|0|0|Production:0|Conservative:5 Agrarian:10|0|Omezený vývoz|Limited exports
Trade|export|2|60|30|0|0|Production:30 Research:20 TaxIncome:20|Democratic:10|0|Podpora vývozu|Export promotion
Trade|free|3|80|30|0|0|Production:60 Research:50 TaxIncome:40 ConsumerNeed:30|Democratic:15 Socialist:-5 Fascist:-15|0|Volný obchod|Free trade
WorkHours|forty|0|80|30|0|0|Production:-50 Stability:40 Weariness:-5|Socialist:30 Communist:15 Conservative:-20|0|Čtyřicetihodinový týden|Forty-hour week
WorkHours|standard|1|50|30|0|0|Production:0||0|Osmačtyřicetihodinový týden|Forty-eight-hour week
WorkHours|long|2|90|30|300|0|Production:60 Stability:-30|Conservative:10 Socialist:-25 Communist:-10|0|Prodloužené směny|Extended shifts
WorkHours|emergency|3|120|30|550|1|Production:110 Stability:-80 Weariness:8|Fascist:10 Socialist:-35|0|Nouzový pracovní režim|Emergency working hours
Taxes|low|0|60|30|0|0|TaxIncome:-250 Stability:30 Production:20|Agrarian:20 Conservative:15|0|Nízké daně|Low taxes
Taxes|normal|1|50|30|0|0|TaxIncome:0||0|Běžné daně|Normal taxes
Taxes|high|2|80|30|0|0|TaxIncome:200 Stability:-30|Socialist:10 Agrarian:-20|0|Vysoké daně|High taxes
Taxes|war|3|110|30|450|0|TaxIncome:400 Stability:-70 Trust:-20|Communist:5 Conservative:-20 Agrarian:-25|0|Válečné daně|War taxes
Spending|austere|0|70|30|0|0|AdminCost:-200 Stability:-40 Construction:-50|Conservative:15 Socialist:-20|0|Úsporný rozpočet|Austerity budget
Spending|balanced|1|50|30|0|0|AdminCost:0||0|Vyrovnaný rozpočet|Balanced budget
Spending|stimulus|2|80|30|0|0|AdminCost:200 Construction:150 Stability:20|Socialist:15 Democratic:5 Conservative:-15|0|Veřejné práce|Public works programme
Rationing|none|0|50|14|0|0|Stability:10||0|Bez přídělů|No rationing
Rationing|basic|1|60|14|200|0|ConsumerNeed:-100 Stability:-10|Socialist:5|0|Základní příděly|Basic rationing
Rationing|strict|2|90|14|450|0|ConsumerNeed:-250 Stability:-50 Weariness:4|Communist:5 Agrarian:-15|0|Přísné příděly|Strict rationing
Education|basic|0|40|60|0|0|Research:-50 AdminCost:-50||0|Základní školství|Basic schooling
Education|public|1|70|90|0|0|Research:0|Socialist:10 Democratic:5|0|Veřejné školství|Public education
Education|technical|2|110|120|0|0|Research:60 AdminCost:80 Production:15|Socialist:10 Democratic:10|0|Technické školství|Technical education
ResearchPolicy|civil|0|50|45|0|0|Research:20 Construction:20|Democratic:5|0|Civilní výzkum|Civil research
ResearchPolicy|mixed|1|50|45|0|0|Research:0||0|Smíšený výzkum|Mixed research
ResearchPolicy|military|2|90|45|250|0|Research:40 ConsumerNeed:30 Stability:-10|Fascist:10 Conservative:5|0|Vojenský výzkum|Military research
Industry|private|0|50|60|0|0|Production:20 ArmsOutput:-50|Conservative:10 Democratic:10 Communist:-25|0|Soukromý průmysl|Private industry
Industry|licensed|1|80|60|100|0|ArmsOutput:30|Conservative:5|0|Státní zakázky|State contracts
Industry|directed|2|120|90|300|0|ArmsOutput:80 AdminCost:60 TaxIncome:-20|Fascist:10 Socialist:10 Conservative:-10|0|Řízený průmysl|Directed industry
Industry|nationalised|3|180|120|0|0|ArmsOutput:80 Construction:80 AdminCost:150 Corruption:30 Production:-20|Communist:35 Socialist:15 Conservative:-35 Agrarian:-20|0|Znárodněný průmysl|Nationalised industry
Health|minimal|0|40|45|0|0|Medical:-150 AdminCost:-40||0|Minimální péče|Minimal care
Health|insurance|1|70|60|0|0|Medical:0|Socialist:10|0|Zdravotní pojištění|Health insurance
Health|public|2|120|90|0|0|Medical:200 AdminCost:120 Stability:20|Socialist:25 Communist:10 Conservative:-10|0|Veřejné zdravotnictví|Public health service
LocalGov|central|0|70|60|0|0|AdminCost:-50 Resistance:40 Influence:10|Fascist:15 Communist:10|0|Centrální správa|Central administration
LocalGov|mixed|1|50|60|0|0|AdminCost:0||0|Okresní samospráva|District self-government
LocalGov|autonomy|2|120|90|0|0|AdminCost:80 Stability:30 Resistance:-60 Influence:-10|Agrarian:20 Democratic:10 Fascist:-25|0|Zemská autonomie|Regional autonomy
Occupation|lenient|0|60|14|0|0|Occupation:-150 Resistance:-150||0|Mírná správa|Lenient administration
Occupation|civil|1|50|14|0|0|Occupation:0 Resistance:-50||0|Civilní správa|Civil administration
Occupation|military|2|60|14|0|0|Occupation:100 Resistance:50||0|Vojenská správa|Military administration
Occupation|extractive|3|80|14|300|0|Occupation:250 Resistance:250 Diplomacy:-50|Fascist:10 Democratic:-20|0|Tvrdé využívání|Harsh exploitation"""
KN = dict(Conscription='Odvod do armády|Conscription', Economy='Mobilizace ekonomiky|Economic mobilisation', Trade='Zahraniční obchod|Foreign trade', WorkHours='Pracovní doba|Working hours', Taxes='Daně|Taxation', Spending='Státní rozpočet|State budget', Rationing='Přídělový systém|Rationing', Education='Vzdělávání|Education', ResearchPolicy='Výzkum|Research policy', Industry='Průmyslová výroba|Industrial policy', Health='Zdravotnictví|Health care', LocalGov='Místní samospráva|Local government', Occupation='Správa okupovaných oblastí|Occupation policy')
lw = []
for l in LW.split('\n'):
    k, i, lv, inf, d, ws, war, m, sup, mo, cs, en = l.split('|'); lw.append(dict(id=k.lower() + '_' + i, kind=k, level=int(lv), influence=int(inf), days=int(d), min_war_support=int(ws), war=war == '1', mods=mods(m), support=mods(sup), money=int(mo))); T('law.' + k.lower() + '_' + i, cs, en)
for k, v in KN.items(): cs, en = v.split('|'); T('lawkind.' + k, cs, en)
dump('laws', lw)
# ---- technologies: branch|id|year|cost|requires|mods|unlocks|quality of good|quality +|cs|en
TC = """industry|assembly|1936|90||Production:50|||0|Pásová výroba|Assembly lines
industry|machine_tools|1938|110|assembly|Production:50 ArmsOutput:30|||0|Přesné obráběcí stroje|Precision machine tools
industry|standard_parts|1940|130|machine_tools|Production:50 ArmsOutput:50|||0|Normalizované díly|Standardised parts
industry|dispersed|1941|130|standard_parts|Repair:200 Production:30|||0|Rozptýlený průmysl|Dispersed industry
industry|statistics_control|1943|160|standard_parts|Production:70 ArmsOutput:60|||0|Statistická kontrola jakosti|Statistical quality control
industry|flow_plants|1945|190|statistics_control|Production:80|||0|Proudová výroba|Flow production
construction|steel_frames|1936|80||Construction:60|||0|Ocelové konstrukce|Steel framing
construction|earth_machinery|1938|100|steel_frames|Construction:80|||0|Zemní stroje|Earth-moving machinery
construction|prefabrication|1941|130|earth_machinery|Construction:100|||0|Prefabrikace|Prefabrication
construction|field_works|1939|100|steel_frames|FortBonus:100 Entrench:100|||0|Polní opevňování|Field fortification
construction|reconstruction_plans|1944|150|prefabrication|Construction:120 Repair:200|||0|Plány obnovy|Reconstruction planning
energy|regional_grid|1936|90||Energy:80|||0|Regionální rozvodná síť|Regional grid
energy|efficient_boilers|1938|110|regional_grid|Energy:80|||0|Vysokotlaké kotle|High-pressure boilers
energy|synthetic_fuel|1937|120||SynthFuel:300|||0|Syntetické palivo|Synthetic fuel
energy|synthetic_fuel_2|1941|150|synthetic_fuel|SynthFuel:400|||0|Zdokonalená hydrogenace|Improved hydrogenation
energy|national_grid|1942|150|efficient_boilers|Energy:120|||0|Celostátní soustava|National grid
agriculture|fertilisers|1936|80||Farming:60|||0|Průmyslová hnojiva|Industrial fertilisers
agriculture|tractors|1938|110|fertilisers|Farming:80 Recruit:3|||0|Traktorové stanice|Tractor stations
agriculture|seed_selection|1940|120|fertilisers|Farming:70|||0|Šlechtěné osivo|Selected seed
agriculture|food_preserving|1941|110|seed_selection|Farming:30 SupplyUse:-40|||0|Konzervace potravin|Food preservation
transport|heavy_rails|1936|90||Transport:80|||0|Těžké kolejnice|Heavy rails
transport|signalling|1938|110|heavy_rails|Transport:80|||0|Ústřední řízení provozu|Centralised traffic control
transport|diesel_traction|1941|140|signalling|Transport:80 Fuel:20|||0|Motorová trakce|Diesel traction
transport|container_loading|1943|150|signalling|Transport:100 Convoys:60|||0|Jednotné nakládání|Unit loading
logistics|motor_columns|1937|90||SupplyUse:-40 Speed:20|||0|Motorové kolony|Motor columns
logistics|field_depots|1939|110|motor_columns|SupplyUse:-50|||0|Polní sklady|Field depots
logistics|supply_statistics|1941|130|field_depots|SupplyUse:-60 Planning:40|||0|Plánování zásob|Supply planning
logistics|forward_repair|1942|140|field_depots|Repair:200 Recovery:50|||0|Předsunuté opravny|Forward workshops
medicine|field_hospitals|1936|80||Medical:100|||0|Polní nemocnice|Field hospitals
medicine|sulfa_drugs|1938|100|field_hospitals|Medical:120|||0|Sulfonamidy|Sulfa drugs
medicine|blood_service|1940|120|sulfa_drugs|Medical:120 Recovery:30|||0|Transfuzní služba|Blood transfusion service
medicine|antibiotics|1943|170|blood_service|Medical:200|||0|Antibiotika|Antibiotics
communication|field_radio|1936|80||Cohesion:30 Planning:20|||0|Polní radiostanice|Field radio
communication|army_networks|1939|110|field_radio|Cohesion:40 Planning:40|||0|Armádní spojovací sítě|Army signal networks
communication|air_ground_link|1941|130|army_networks|AirSupport:100|||0|Spojení letectva a pěchoty|Air-ground liaison
communication|state_broadcasting|1937|80||Stability:15 WarSupport:15|||0|Státní rozhlas|State broadcasting
electronics|radio_ranging|1937|110||Detection:80 Intel:20|||0|Radiolokace|Radio ranging
electronics|calculating_machines|1939|120||Research:50|||0|Počítací stroje|Calculating machines
electronics|warning_chain|1940|130|radio_ranging|Detection:120 AirCombat:30|||0|Řetězec hlásných stanic|Warning chain
electronics|cipher_machines|1941|140|calculating_machines|Intel:120|||0|Šifrovací stroje|Cipher machines
electronics|centimetric_radar|1943|170|warning_chain|Detection:150 AntiSub:100|||0|Centimetrový radar|Centimetric radar
electronics|electronic_computer|1944|200|cipher_machines|Research:100 Intel:80|||0|Elektronkový počítač|Electronic computer
land|rifles_1936|1936|80|||||0|Moderní pušky|Modern rifles
land|automatic_weapons|1938|110|rifles_1936|||SmallArms|80|Automatické zbraně|Automatic weapons
land|squad_weapons|1941|140|automatic_weapons|||SmallArms|100|Zbraně družstva|Squad weapons
land|assault_weapons|1943|170|squad_weapons|||SmallArms|120|Úderné zbraně|Assault weapons
land|modern_guns|1938|110||||Artillery|80|Moderní děla|Modern field guns
land|long_guns|1940|140|modern_guns|||Artillery|100|Dalekonosná děla|Long-range guns
land|rocket_guns|1943|170|long_guns|||Artillery|120|Salvové dělostřelectvo|Rocket artillery
land|dual_guns|1939|120|modern_guns|||AntiAir|100|Víceúčelové kanony|Dual-purpose guns
land|heavy_guns|1942|150|dual_guns|||AntiAir|140|Těžké protitankové kanony|Heavy anti-tank guns
land|marines|1938|110|rifles_1936|Landing:150|Marine||0|Námořní pěchota|Marines
land|airborne|1939|130|rifles_1936||Airborne||0|Výsadkové vojsko|Airborne forces
land|motorisation|1936|80|||Motorized||0|Motorizace pěchoty|Motorised infantry
land|support_kit|1938|100||||Support|100|Moderní podpůrné vybavení|Modern support kit
armour|light_tank_2|1938|110||||LightTanks|120|Nové lehké tanky|Improved light tanks
armour|medium_armour|1938|140|light_tank_2||MediumTanks||0|Střední tanky|Medium tanks
armour|medium_tank_2|1941|160|medium_armour|||MediumTanks|150|Zdokonalené střední tanky|Improved medium tanks
armour|medium_tank_3|1943|190|medium_tank_2|||MediumTanks|180|Pozdní střední tanky|Late medium tanks
armour|heavy_armour|1941|180|medium_armour||HeavyTanks||0|Těžké tanky|Heavy tanks
armour|heavy_tank_2|1944|210|heavy_armour|||HeavyTanks|180|Zdokonalené těžké tanky|Improved heavy tanks
armour|mechanisation|1940|150|medium_armour||Mechanized||0|Mechanizovaná pěchota|Mechanised infantry
aviation|metal_fighters|1937|110||||Fighters|120|Celokovové stíhačky|All-metal fighters
aviation|fighter_2|1940|150|metal_fighters|||Fighters|150|Stíhačky nové generace|New generation fighters
aviation|fighter_3|1943|190|fighter_2|||Fighters|180|Pozdní pístové stíhačky|Late piston fighters
aviation|jet_fighters|1945|260|fighter_3|||Fighters|300|Proudové stíhačky|Jet fighters
aviation|fast_bombers|1937|110||||Bombers|100|Rychlé bombardéry|Fast bombers
aviation|heavy_bombers|1941|170|fast_bombers|AirRange:200||Bombers|160|Dálkové bombardéry|Long-range bombers
aviation|bomb_sights|1943|170|heavy_bombers|||Bombers|140|Přesné zaměřovače|Precision sights
aviation|air_transport|1938|100||||TransportPlanes|120|Dopravní letectvo|Air transport
aviation|observation_planes|1939|100||||ReconPlanes|140|Dálkový průzkum|Long-range reconnaissance
aviation|airfield_service|1939|110||AirSupport:50 Repair:100|||0|Letištní služba|Airfield service
naval|naval_aviation|1936|110|||NavalPlanes||0|Námořní letectvo|Naval aviation
naval|carrier_aviation|1937|150|naval_aviation||Carrier||0|Palubní letectvo|Carrier aviation
naval|torpedo_planes|1940|150|naval_aviation|||NavalPlanes|160|Torpédové letouny|Torpedo aircraft
naval|sonar|1937|110||AntiSub:120|||0|Podvodní lokátor|Sonar
naval|convoy_system|1940|130|sonar|AntiSub:120 Convoys:120|||0|Soustava konvojů|Convoy system
naval|long_subs|1939|130||SubCombat:150|||0|Oceánské ponorky|Ocean-going submarines
naval|fast_subs|1943|180|long_subs|SubCombat:250|||0|Rychlé ponorky|Fast submarines
naval|fire_control|1938|120||NavalCombat:80|||0|Řízení palby|Fire control
naval|radar_fire|1942|160|fire_control|NavalCombat:140|||0|Radarové řízení palby|Radar fire control
naval|landing_craft|1941|150|marines|Landing:300|||0|Výsadkové čluny|Landing craft
naval|welded_hulls|1941|140||Convoys:80 NavalCombat:40|||0|Svařované trupy|Welded hulls
recon|patrol_methods|1936|70||Intel:40 Detection:20|||0|Metody hlídkování|Patrol methods
recon|photo_reading|1938|100|patrol_methods|Intel:70|||0|Čtení leteckých snímků|Photo interpretation
recon|deep_recon|1941|130|photo_reading|Intel:90 Planning:40|||0|Hloubkový průzkum|Deep reconnaissance
recon|signals_intercept|1940|130|patrol_methods|Intel:100|||0|Radiový odposlech|Signals interception
organisation|staff_work|1936|80||Planning:60|||0|Štábní práce|Staff work
organisation|training_reform|1938|100|staff_work|Training:120|||0|Reforma výcviku|Training reform
organisation|corps_system|1940|130|staff_work|Cohesion:30 Planning:60|||0|Sborové velení|Corps command
organisation|replacement_system|1942|140|training_reform|Recovery:80 Training:80|||0|Doplňovací systém|Replacement system
organisation|civil_administration|1939|100||AdminCost:-80 Occupation:50|||0|Reforma správy|Administrative reform
doctrine|combined_arms|1937|110||LandPressure:40|||0|Součinnost zbraní|Combined arms
doctrine|deep_operations|1940|150|combined_arms|LandPressure:50 Speed:60|||0|Hluboké operace|Deep operations
doctrine|elastic_defence|1941|150|combined_arms|LandResistance:70|||0|Pružná obrana|Elastic defence
doctrine|fire_preparation|1941|150|combined_arms|ArtilleryPower:120|||0|Dělostřelecká příprava|Artillery preparation
doctrine|joint_operations|1943|180|deep_operations|AirSupport:120 Landing:200|||0|Společné operace|Joint operations
doctrine|winter_warfare|1939|110||WinterFight:300|||0|Zimní boj|Winter warfare
special|synthetic_rubber|1938|130||SynthRubber:400|||0|Syntetický kaučuk|Synthetic rubber
special|synthetic_rubber_2|1942|160|synthetic_rubber|SynthRubber:600|||0|Velkovýroba kaučuku|Mass synthetic rubber
special|rocketry|1942|220||Research:30|||0|Raketový výzkum|Rocket research
special|nuclear_physics|1939|200|calculating_machines|Research:30|||0|Jaderná fyzika|Nuclear physics
special|reactor|1943|320|nuclear_physics|Energy:100 Research:50|||0|Pokusný reaktor|Experimental reactor
special|penicillin_mass|1945|200|antibiotics|Medical:200 Stability:20|||0|Velkovýroba léčiv|Mass drug production
special|world_economy|1946|180|reconstruction_plans|Production:60 Diplomacy:80|||0|Poválečná hospodářská spolupráce|Post-war economic cooperation"""
tc = []
for l in TC.split('\n'):
    f = l.split('|'); br, i, y, c, rq, m = f[:6]; cs, en = f[-2:]; mid = [x for x in f[6:-2]]
    goods_ = {g['id'] for g in goods}; un = ''; qo = ''; q = 0
    vals = [x for x in mid if x]
    if vals and vals[-1].lstrip('-').isdigit(): q = int(vals[-1]); vals = vals[:-1]
    if vals: 
        if q: qo = vals[0]
        else: un = vals[0]
    tc.append(dict(id=i, branch=br, year=int(y), cost=int(c), requires=[rq] if rq else [], mods=mods(m), unlocks=[un] if un else [], quality=q, quality_of=qo)); T('tech.' + i, cs, en)
ids = {t['id'] for t in tc}
for t in tc:
    for r in t['requires']: assert r in ids, (t['id'], r)
dump('techs', tc); print('techs', len(tc))
BR = dict(industry='Průmyslová výroba|Industrial production', construction='Stavebnictví|Construction', energy='Energetika|Energy', agriculture='Zemědělství|Agriculture', transport='Doprava|Transport', logistics='Logistika|Logistics', medicine='Zdravotnictví|Medicine', communication='Komunikace|Communications', electronics='Elektronika|Electronics', land='Pozemní vybavení|Land equipment', armour='Obrněná technika|Armour', aviation='Letecká technika|Aviation', naval='Námořní technika|Naval technology', recon='Průzkum|Reconnaissance', organisation='Vojenská organizace|Military organisation', doctrine='Vojenské doktríny|Military doctrine', special='Zvláštní projekty|Special projects')
for k, v in BR.items(): cs, en = v.split('|'); T('branch.' + k, cs, en)
# ---- traits of ministers and commanders
TT = """industrialist|any|Production:30|Průmyslník|Industrialist
financier|any|TaxIncome:60|Finančník|Financier
diplomat|any|Diplomacy:80|Zkušený vyjednavač|Seasoned negotiator
reformer|any|Stability:20 AdminCost:-40|Reformátor|Reformer
populist|any|Trust:20 Corruption:10|Lidový řečník|Popular orator
hardliner|any|WarSupport:25 Diplomacy:-40|Zastánce tvrdé linie|Hard-liner
pacifist|any|Weariness:-4 WarSupport:-25 Stability:15|Odpůrce války|Opponent of war
organiser|any|Transport:40 SupplyUse:-20|Organizátor|Organiser
scientist|any|Research:50|Vědec|Scientist
agrarian|any|Farming:50|Znalec venkova|Man of the countryside
policeman|any|Resistance:-60 Trust:-10|Strážce pořádku|Guardian of order
strategist|any|Planning:60|Stratég|Strategist
drillmaster|any|Training:80|Vychovatel vojska|Drillmaster
fortifier|any|FortBonus:80 LandResistance:20|Stavitel pevností|Fortress builder
tank_advocate|any|ArmourPower:60|Zastánce obrněných vojsk|Armour advocate
air_advocate|any|AirCombat:50 AirSupport:40|Zastánce letectva|Air power advocate
sea_lord|any|NavalCombat:50 Convoys:30|Znalec moře|Man of the sea
frugal|any|AdminCost:-80 SupplyUse:-20|Úsporný správce|Frugal manager
corrupt|any|Corruption:40 Influence:10|Prospěchář|Profiteer
cautious|any|Stability:15 LandPressure:-15|Opatrný|Cautious"""
tr = []
for l in TT.split('\n'): i, po, m, cs, en = l.split('|'); tr.append(dict(id=i, post=po, mods=mods(m))); T('trait.' + i, cs, en)
dump('traits', tr)
dump('balance', dict(base_work=40, food_per_thousand=1, consumer_per_thousand=1, wages_per_soldier=1, tax_per_worker=6, values=dict(
 food_per_million=1000, consumer_base=20, consumer_dev=230, rail_capacity=14, road_capacity=5, port_capacity=30, hub_capacity=30, merchant_capacity=24, train_capacity=22, tax_per_million_workers=260, soldier_wage_per_10000=11, equipment_upkeep_per_division=8, admin_per_million=11, social_per_million=18, research_cost=20, crew_work=30, crew_wage=9, arms_wage=1, interest_permille_year=40, research_base=10, influence_daily=12, election_campaign_days=60,
 supply_food=22, supply_munitions_idle=6, supply_munitions_fight=48, supply_fuel_per_point=3, supply_spares=8, store_days=7, casualty_dead=300, casualty_wounded=520, casualty_missing=180, wounded_return_days=60, resistance_garrison=8, capture_stock=500, damage_combat=6, air_sortie_fuel=3, ship_fuel_scale=1, landing_prep_days=10, battle_pace=180, recovery_pace=130, advance_speed=380, advance_speed_mobile=600, consolidate_hours=36, consolidate_hours_mobile=10, entrench_bonus=600, homeland_bonus=1150, farm_base=1080)))
MN = dict(Production='Výroba|Production', ArmsOutput='Zbrojní výroba|Arms output', Construction='Rychlost výstavby|Construction speed', Extraction='Těžba|Extraction', Farming='Zemědělství|Farming', Energy='Výkon elektráren|Power output', Research='Výzkum|Research', Transport='Dopravní kapacita|Transport capacity', SupplyUse='Spotřeba zásob|Supply use', Fuel='Spotřeba paliva|Fuel use', TaxIncome='Daňové příjmy|Tax income', ConsumerNeed='Potřeba spotřebního zboží|Consumer goods need', Recruit='Branci z 1 000 obyvatel|Recruits per 1,000 people', Training='Rychlost výcviku|Training speed', Stability='Stabilita|Stability', Trust='Důvěra|Trust', WarSupport='Podpora války|War support', Weariness='Růst únavy z války|War weariness growth', AdminCost='Náklady správy|Administration cost', Corruption='Korupce|Corruption', LandPressure='Útočný tlak|Attack pressure', LandResistance='Obranná odolnost|Defensive resistance', Cohesion='Soudržnost|Cohesion', Recovery='Zotavení jednotek|Unit recovery', Speed='Rychlost pochodu|March speed', Entrench='Zakopání|Entrenchment', Planning='Příprava operací|Operation planning', ArmourPower='Účinnost tanků|Armour power', ArtilleryPower='Účinnost dělostřelectva|Artillery power', AirCombat='Letecký boj|Air combat', AirSupport='Letecká podpora|Air support', AirRange='Dolet|Air range', NavalCombat='Námořní boj|Naval combat', SubCombat='Ponorkový boj|Submarine combat', AntiSub='Boj proti ponorkám|Anti-submarine warfare', Convoys='Ochrana konvojů|Convoy protection', Detection='Zjišťování cílů|Detection', Intel='Zpravodajství|Intelligence', Medical='Zdravotní péče|Medical care', Repair='Opravy|Repairs', Resistance='Odpor v okupovaných oblastech|Resistance in occupied areas', Occupation='Výnos okupace|Occupation yield', Diplomacy='Diplomatická váha|Diplomatic weight', Influence='Politický vliv|Political influence', SynthFuel='Syntetické palivo|Synthetic fuel', SynthRubber='Syntetický kaučuk|Synthetic rubber', FortBonus='Účinek opevnění|Fortification effect', WinterFight='Boj v zimě|Winter fighting', Landing='Vylodění|Amphibious landing', AntiAirFire='Protivzdušná palba|Anti-air fire', FactoryLimit='Meze průmyslu|Industrial limits')
for k, v in MN.items(): cs, en = v.split('|'); T('mod.' + k, cs, en)
E2 = {'gov': dict(Parliamentary='Parlamentní demokracie|Parliamentary democracy', Presidential='Prezidentská republika|Presidential republic', ConstitutionalMonarchy='Konstituční monarchie|Constitutional monarchy', AbsoluteMonarchy='Absolutní monarchie|Absolute monarchy', Authoritarian='Autoritářská vláda|Authoritarian government', Military='Vojenská vláda|Military government', Communist='Komunistická vláda|Communist government', Fascist='Fašistický režim|Fascist regime', Transitional='Přechodná vláda|Transitional government', Exile='Exilová vláda|Government in exile'),
 'bloc': dict(Democratic='Demokraté|Democrats', Conservative='Konzervativci|Conservatives', Socialist='Socialisté|Socialists', Communist='Komunisté|Communists', Fascist='Fašisté|Fascists', Agrarian='Agrárníci|Agrarians'),
 'ind': dict(Trust='Důvěra obyvatelstva|Public trust', Stability='Stabilita vlády|Government stability', Cohesion='Soudržnost kabinetu|Cabinet cohesion', Mobilisation='Podpora mobilizace|Support for mobilisation', WarSupport='Podpora války|War support', Weariness='Únava z války|War weariness', Influence='Politický vliv|Political influence', Reputation='Mezinárodní pověst|International reputation', Corruption='Korupce|Corruption', Reliability='Důvěryhodnost závazků|Reliability of commitments'),
 'cat': dict(Food='Základní potřeby|Basic needs', Promise='Vládní závazky|Government commitments', Industry='Průmysl|Industry', Military='Armáda|Military', Humanitarian='Humanitární doprava|Humanitarian transport', Trade='Zahraniční obchod|Foreign trade', Construction='Výstavba|Construction'),
 'wx': dict(Clear='Jasno|Clear', Overcast='Zataženo|Overcast', Rain='Déšť|Rain', HeavyRain='Silný déšť|Heavy rain', Thunder='Bouřky|Thunderstorms', Snow='Sněžení|Snow', Frost='Mráz|Frost', Heat='Vedra|Heat', Mud='Bláto|Mud', Fog='Mlha|Fog', SeaStorm='Námořní bouře|Storm at sea', Flood='Záplavy|Flood'),
 'post': dict(head='Hlava státu|Head of state', pm='Předseda vlády|Head of government', foreign='Ministr zahraničí|Foreign minister', defence='Ministr obrany|Defence minister', finance='Ministr financí|Finance minister', industry='Ministr průmyslu|Industry minister', transport='Ministr dopravy|Transport minister', interior='Ministr vnitra|Interior minister', agriculture='Ministr zemědělství|Agriculture minister', research='Ministr výzkumu a školství|Education and research minister', staff='Náčelník generálního štábu|Chief of the general staff', army='Velitel pozemních sil|Commander of land forces', air='Velitel letectva|Commander of the air force', navy='Velitel námořnictva|Commander of the navy')}
for p, d in E2.items():
    for k, v in d.items(): cs, en = v.split('|'); T(f'{p}.{k}', cs, en)
open(ROOT + '/tools/loc/rules.tsv', 'w').write('\n'.join(loc) + '\n'); print('loc', len(loc))
