"""Lists text keys used by the simulation and client that have no translation. Keys built from data are expanded below."""
import re, glob, json, os
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); os.chdir(root)
have = {}; en = {}
for p in glob.glob('data/localization/cs/*.json'): have.update(json.load(open(p)))
for p in glob.glob('data/localization/en/*.json'): en.update(json.load(open(p)))
used = {}
def use(k, src): used.setdefault(k, src)
def enum(name, path='src/Simulation'):
    for p in glob.glob(path + '/**/*.cs', recursive=True):
        m = re.search(r'enum %s\s*(?::\s*\w+)?\s*\{([^}]*)\}' % name, open(p, encoding='utf8').read())
        if m: return [x.strip() for x in m.group(1).replace('\n', ' ').split(',') if x.strip() and x.strip() != 'Count']
    raise SystemExit('enum ' + name)
pre = 'log|plan|planm|re|cmdr|ops|tool|ability|cause|part|offer|why|err|war|peace|order|army|air|navy|sea|act|op|line|promise|event|land|build|research|money|law|post|trait|treaty|status|gov|bloc|ind|mod|good|bld|ship|bat|term|goalkind|note|battle|report|supply|intel|season|weather|terrain|day|month|kind|div|wing|fleet|tpl|alliance|cat|ai|trade|route|block|design|template|short|fuel|diplo|status|score'
for p in glob.glob('src/Simulation/**/*.cs', recursive=True) + glob.glob('src/Client/**/*.cs', recursive=True):
    s = open(p, encoding='utf8').read(); b = os.path.basename(p)
    for m in re.finditer(r'"@?((?:%s)\.[a-z_0-9A-Z.]+)[|"]' % pre, s): use(m.group(1), b)
    if 'Simulation' in p:
        for m in re.finditer(r'"@?([a-z]+\.[a-z_0-9A-Z.]+)["|]', s):
            if not m.group(1).startswith('balance.'): use(m.group(1), b)
    if 'Client' in p:
        for m in re.finditer(r'"([a-z][a-z0-9_]*\.[A-Za-z0-9_.]+)"(?!\s*\+)', s):
            k = m.group(1)
            if not re.search(r'\.(json|bin|wav|png|cfg|svg|gdshader)$', k): use(k, b)
def each(prefix, items, src='data', suffix=('',)):
    for i in items:
        for x in suffix: use(prefix + i + x, src)
modes = re.findall(r'Id = "([a-z]+)"', open('src/Client/World/MapModes.cs').read()); each('mode.', modes); each('monthn.', map(str, range(1, 13)))
S = open('src/Client/World/Book.cs').read() + open('src/Client/World/BookState.cs').read() + open('src/Client/World/BookForces.cs').read()
each('book.', re.findall(r'\["(\w+)"\] = \[new\(', S)); each('page.', set(re.findall(r'new\("(\w+)", \w+Page\)', S)))
each('airm.', enum('AirMission')); each('navm.', enum('NavalMission')); each('divm.', enum('DivMode')); each('opst.', enum('OpState')); each('ofst.', enum('OfferState')); each('ship_state.', enum('ShipState')); each('treaty.', enum('TreatyKind')); each('ind.', enum('Ind')); each('wx.', enum('Weather')); each('ter.', enum('Terrain')); each('ship.', enum('ShipClass')); each('mod.', enum('Mod')); each('cat.', enum('Cat')); each('good.', enum('Good')); each('bld.', enum('Bld')); each('gov.', enum('GovType')); each('bloc.', enum('Bloc')); each('lawkind.', enum('LawKind'))
O = open('src/Simulation/Military/OperationSystem.cs').read(); kinds = re.search(r'Kinds = \[([^\]]*)', O).group(1); each('opk.', re.findall(r'"(\w+)"', kinds), 'op', ('', '.d')); ops = re.findall(r'"(\w+)"', re.search(r'ConditionOps = \[([^\]]*)', O).group(1)); each('cond.', ops, 'op'); each('condn.', ops, 'op')
each('op.wait_', ops, 'op'); each('op.abort_', ops + ['not'], 'op'); each('op.retreat_', ops + ['not'], 'op'); num = [o for o in ops if o not in ('always', 'hold_days', 'after', 'previous', 'daylight', 'control')]; each('op.need_', num, 'op'); each('op.stop_', num, 'op'); each('op.back_', num, 'op'); each('opc.', ['ge', 'gt', 'le', 'lt', 'eq', 'ne', 'yes'], 'op'); use('op.wait_not', 'op')
D = open('src/Simulation/Diplomacy/DiplomacySystem.cs').read(); ok = re.findall(r'"(\w+)"', re.search(r'OfferKinds = \[([^\]]*)', D).group(1)); each('offer.', ok, 'diplo', ('', '.d')); each('act.', ['improve', 'protest', 'condemn', 'embargo', 'lift_embargo'], 'diplo', ('', '.d'))
L = open('src/Simulation/Military/LandSystem.cs').read()
C = open('src/Simulation/World/CommandSystem.cs').read(); each('cmdname.', re.findall(r'On\("\w+", "(\w+)"', C), 'command')
each('peace.k_', ['cede', 'return', 'release', 'restore', 'found', 'puppet', 'reparations', 'demilitarise', 'guarantee', 'transit', 'port', 'reconstruction', 'autonomy', 'prisoners', 'white', 'regions', 'annex'])
each('logk.', set(re.findall(r'\.?Log\("(\w+)"', ''.join(open(p).read() for p in glob.glob('src/Simulation/**/*.cs', recursive=True) if 'Training' not in p)))); each('del.', re.findall(r'\("(\w+)", (?:1|2|4|8|16|32|64|128|256|512)\)', S[S.index('Offices'):][:400]), 'del', ('', '.d')); each('del.limit', map(str, range(6))); each('stat.', re.findall(r'\("(\w+)", s => s\.', S)); each('promise.k_', ['deliver', 'build', 'reserve', 'civil_share']); each('ar.order', '0123', 'ar', ('', '.d')); each('mo.s', ['0', '500', '1000'], 'mo', ('', '.d')); each('ds.p', '012345'); each('src.', '0123'); each('alert.', '01234'); each('bu.r_', ['tax', 'social', 'research', 'upkeep'], 'bu', ('', '.d')); each('bu.', ['income', 'taxes', 'trade', 'aid', 'spending', 'army', 'building', 'research', 'admin', 'social', 'production', 'interest', 'other'])
G = open('src/Client/World/Guide.cs').read(); each('guide.', re.findall(r'\("(\w+)", \(\) =>', G), 'guide', ('', '.t')); each('diff.', ['very_easy', 'easy', 'normal', 'hard', 'very_hard']); each('scen.w', ['1937', '1941'], 'ng', ('', '.d', '.s'))
import json as _j
_c=_j.load(open('data/scenarios/congress.json')) if '//' not in open('data/scenarios/congress.json').read() else _j.loads(re.sub(r'^\s*//.*$','',open('data/scenarios/congress.json').read(),flags=re.M))
each('con.issue.', [i['id'] for i in _c['issues']]); each('con.opt.', [o for i in _c['issues'] for o in i['options']], 'con', ('', '.d')); each('con.party.', [p['id'] for p in _c['parties']], 'con', ('', '.d')); each('con.goal.', ['port','supplies','withdrawal','area']); each('con.focus', ['.port','.rail','.area','_tip.port','_tip.rail','_tip.area']); each('con.log.incident', '012'); each('isl.route.', ['north','direct','south'], 'isl', ('', '.d')); each('isl.air.', ['recon','cover','rest'])
try:
    for d in json.load(open('data/rules/laws.json')): use('law.' + d['id'], 'laws')
    for d in json.load(open('data/rules/techs.json')): use('tech.' + d['id'], 'techs')
    for d in json.load(open('data/rules/products.json')): use('prod.' + d['id'], 'products')
    for d in json.load(open('data/rules/battalions.json')): use('bat.' + d['id'], 'battalions')
    for d in json.load(open('data/rules/traits.json')): use('trait.' + d['id'], 'traits')
except Exception as e: print('rules:', e)
# effects of event options, the way EffectText in Dialogs.cs names them
named = dict(stock='good.', treaty='treaty.', endtreaty='treaty.', alliance='alliance.', mod='mod.', damage='bld.', region='in.', build='bld.', gov='gov.', party='bloc.', law='law.', tech='tech.', minister='post.')
for p in glob.glob('tools/content/events/*.ev'):
    for l in open(p, encoding='utf8'):
        if not l.startswith('O '): continue
        for fx in l.split('|')[2].split(';'):
            t = fx.split()
            if not t: continue
            if t[0] in named: use(named[t[0]] + t[1], 'event')
            elif t[0] == 'ind': use('ind.' + (t[2] if len(t) > 3 else t[1]), 'event')
            elif t[0] == 'relall' and t[1] != 'all': use('bloc.' + t[1], 'event')
miss = sorted(k for k in used if k not in have and not k.endswith(('.', '_'))); half = sorted(k for k in have if k not in en)
if __name__ == '__main__':
    g = {}
    for k in miss: g.setdefault(k.split('.')[0], []).append(k.split('.', 1)[1])
    for a, b in sorted(g.items()): print(a, len(b), ':', ' '.join(b))
    print('missing', len(miss), 'without English', len(half))
