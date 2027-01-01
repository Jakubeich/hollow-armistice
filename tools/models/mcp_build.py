"""Builds the models and pictures through the MCP server for Blender (mcp-for-blender).

python3 tools/models/mcp_build.py [map|pictures|portraits|all] [--again] [--workers 2] [--only text]

Starts its own Blender window with its own settings folder and port, so a Blender that is already open is never touched.
Every step is a call of the server's tool execute_blender_code. Telemetry and update checks are off."""
import json, os, queue, re, shutil, socket, subprocess, sys, tempfile, threading, time, glob
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); RENDERS = f'{ROOT}/src/Client/assets/renders'; MODELS = f'{ROOT}/src/Client/assets/models'
BLENDER = os.environ.get('BLENDER', '/Applications/Blender.app/Contents/MacOS/Blender'); FIRST_PORT = 9877; FRESH = 2
QUIET = dict(DISABLE_TELEMETRY='true', BLENDER_MCP_DISABLE_TELEMETRY='true', BLENDERMCP_NO_UPDATE_CHECK='1')
START = '''
import bpy
bpy.ops.preferences.addon_enable(module='blender_mcp'); p = bpy.context.preferences.addons['blender_mcp'].preferences
p.port = %d; p.telemetry_consent = False; p.auto_start_server = True; bpy.context.preferences.view.show_splash = False
# steps back would keep every finished scene in memory
bpy.context.preferences.edit.use_global_undo = False; bpy.context.preferences.edit.undo_steps = 0
'''
RUN = '''
import sys, runpy
for n in %r: sys.modules.pop(n, None)
sys.argv = ['blender', '--'] + %r
runpy.run_path(%r, run_name='__main__')
import bpy, gc; bpy.ops.wm.read_homefile(use_empty=True); gc.collect()
'''
def addon():
    """The add-on that belongs to the installed server."""
    found = glob.glob(os.path.expanduser('~/.cache/uv/archive-v0/*/lib/python*/site-packages/blender_mcp/bundled/addon.py'))
    if not found: sys.exit('MCP server není nainstalovaný (uvx mcp-for-blender).')
    return max(found, key=os.path.getmtime)
def busy(port):
    with socket.socket() as s: s.settimeout(.3); return s.connect_ex(('127.0.0.1', port)) == 0
def held(port):
    """A Blender that hangs while it quits keeps its port although it answers nobody."""
    with socket.socket() as s:
        try: s.bind(('127.0.0.1', port)); return False
        except OSError: return True
def full(most=.95):
    """macOS keeps compressed memory in a fixed number of segments. When 98 % are used it pauses programs, so the build waits before that."""
    if sys.platform != 'darwin': return False
    v = [int(x) for x in subprocess.run(['sysctl', '-n', 'vm.compressor.segment.total', 'vm.compressor.segment.limit'], capture_output=True, text=True).stdout.split()]; return len(v) == 2 and v[0] > v[1] * most
class Watch(threading.Thread):
    """Closes a Blender that has stopped using the processor: the system has paused it and it would never answer."""
    def __init__(self, w, limit): super().__init__(daemon=True); self.w, self.limit, self.over, self.paused = w, limit, threading.Event(), False; self.start()
    def run(self):
        last, since = None, time.time()
        while not self.over.wait(4):
            b = self.w.blender
            if b is None: return
            now = subprocess.run(['ps', '-o', 'time=', '-p', str(b.pid)], capture_output=True, text=True).stdout.strip()
            if now != last: last, since = now, time.time()
            elif time.time() - since > self.limit: self.paused = True; b.kill(); return
class Worker:
    """One Blender window and one MCP server that talks to it."""
    def __init__(self, port): self.port = port; self.blender = self.server = None; self.calls = 0; self.id = 0
    def open(self):
        for _ in range(20):
            if not held(self.port): break
            time.sleep(1)
        else:
            while held(self.port): self.port += 2
        self.home = tempfile.mkdtemp(prefix='hollow-blender-'); d = f'{self.home}/scripts/addons'; os.makedirs(d); shutil.copy(addon(), f'{d}/blender_mcp.py'); start = f'{self.home}/start.py'; open(start, 'w').write(START % self.port)
        env = {**os.environ, **QUIET, 'BLENDER_USER_RESOURCES': self.home, 'BLENDER_PORT': str(self.port), 'BLENDER_HOST': 'localhost'}; self.log = open(f'{self.home}/log.txt', 'w')
        self.blender = subprocess.Popen([BLENDER, '--no-window-focus', '--window-geometry', '0', '0', '640', '420', '--python', start], env=env, stdout=self.log, stderr=self.log)
        for _ in range(120):
            if busy(self.port): break
            if self.blender.poll() is not None: raise RuntimeError('Blender ended: ' + open(f'{self.home}/log.txt').read()[-800:])
            time.sleep(.5)
        else: raise RuntimeError('Blender did not open its port')
        self.server = subprocess.Popen(['uvx', '--offline', 'mcp-for-blender'], env=env, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=self.log, text=True, bufsize=1)
        r = self.ask('initialize', dict(protocolVersion='2024-11-05', capabilities={}, clientInfo=dict(name='model-build', version='1'))); self.send('notifications/initialized'); self.name = r['serverInfo']; self.calls = 0
        tools = [t['name'] for t in self.ask('tools/list', {})['tools']]; assert 'execute_blender_code' in tools, tools
        return self
    def send(self, method, params=None, **k): self.server.stdin.write(json.dumps({'jsonrpc': '2.0', 'method': method, **({'params': params} if params is not None else {}), **k}) + '\n'); self.server.stdin.flush()
    def ask(self, method, params):
        self.id += 1; me = self.id; self.send(method, params, id=me)
        while True:
            line = self.server.stdout.readline()
            if not line: raise RuntimeError('MCP server ended')
            m = json.loads(line)
            if m.get('id') == me and 'method' not in m:
                if 'error' in m: raise RuntimeError(str(m['error']))
                return m['result']
            if 'id' in m and 'method' in m: self.server.stdin.write(json.dumps({'jsonrpc': '2.0', 'id': m['id'], 'error': {'code': -32601, 'message': 'not supported'}}) + '\n'); self.server.stdin.flush()
    def code(self, text): r = self.ask('tools/call', dict(name='execute_blender_code', arguments=dict(code=text))); self.calls += 1; return ''.join(c.get('text', '') for c in r['content'])
    def close(self):
        for p in (self.server, self.blender):
            if p and p.poll() is None:
                p.terminate()
                try: p.wait(15)
                except subprocess.TimeoutExpired: p.kill()
        shutil.rmtree(getattr(self, 'home', '') or '/nonexistent', ignore_errors=True); self.server = self.blender = None
OURS = [f[:-3] for f in os.listdir(HERE) if f.endswith('.py')]
def text(f): return open(f'{HERE}/{f}', encoding='utf-8').read()
def jobs(part, again):
    more = ['--again'] if again else []; out = []
    if part in ('map', 'all'):
        for g in sorted(glob.glob(MODELS + '/*.glb')): out.append(('export.py', [MODELS, os.path.basename(g)[:-4]], g))
    if part in ('pictures', 'all'):
        out += [('things.py', ['icons'], f'{RENDERS}/icons_light.png'), ('things.py', ['rings'], f'{RENDERS}/plates.png')]
        for d in ('goods', 'buildings'): out += [('things.py', [d, os.path.basename(f)[:-5]], f) for f in sorted(glob.glob(f'{RENDERS}/{d}/*.webp'))]
        out += [('weapons.py', [os.path.basename(f)[:-5]], f) for f in sorted(glob.glob(f'{RENDERS}/weapons/*.webp')) if not os.path.basename(f).startswith('t_')]
        ev = [os.path.basename(f)[:-5] for f in sorted(glob.glob(f'{RENDERS}/events/*.webp'))]; out += [('scenes.py', ['events', n], f'{RENDERS}/events/{n}.webp') for n in ev if n not in ('pine', 'tree') and not n.startswith('fly_')]
        out += [('scenes.py', ['lands', os.path.basename(f)[:-10]], f) for f in sorted(glob.glob(f'{RENDERS}/lands/*_snow.webp'))]; out += [('scenes.py', ['menu'], f'{RENDERS}/menu.webp'), ('scenes.py', ['sprites'], f'{RENDERS}/events/fly_fighter.webp'), ('scenes.py', ['appicon'], f'{ROOT}/src/Client/icon.png')]
        out += [('weapons.py', ['tanks', f'part={i}/51'] + more, None) for i in range(51)]
    if part in ('portraits', 'all'):
        P = f'{ROOT}/build/models/portraits.json'; subprocess.run([sys.executable, 'people.py'], cwd=HERE, check=True); people = json.load(open(P, encoding='utf-8')); out += [('portrait.py', [P, f'{RENDERS}/portraits', f'part={i}/{len(people)}'] + more, f"{RENDERS}/portraits/{p['file']}.webp") for i, p in enumerate(people)]
    return out
def main():
    a = sys.argv[1:]; part = a[0] if a and not a[0].startswith('--') else 'all'; again = '--again' in a; val = lambda k, d: a[a.index(k) + 1] if k in a else d
    # a step that was finished since the given moment is not repeated, so a stopped build can go on
    since = float(val('--since', time.time() if again else 0)); q = queue.Queue(); n = 0; bad = []; again_ = set(); only = val('--only', '')
    for j in jobs(part, again):
        if only and only not in j[0] + ' ' + ' '.join(j[1]): continue
        if j[2] and os.path.exists(j[2]) and os.path.getmtime(j[2]) > since and (since or part == 'portraits'): continue
        q.put(j); n += 1
    print(n, 'steps', flush=True); lock = threading.Lock(); done = [0]; t0 = time.time(); pauses = {}
    def work(port):
        w = Worker(port); tries = 0
        try:
            while True:
                try: s, args, f = q.get_nowait()
                except queue.Empty: return
                dog = None
                try:
                    if full(.95 if w.blender is None else .97):
                        w.close(); print('waiting for free memory', flush=True)
                        while full(): time.sleep(10)
                    # Blender keeps some memory after every picture, a new window gives it back
                    if w.calls >= {'portrait.py': FRESH, 'scenes.py': 2}.get(s, 30): w.close()
                    if w.blender is None:
                        w.open()
                        with lock: print('MCP', w.name, 'port', port, flush=True)
                    t = time.time(); dog = Watch(w, 90 if s == 'scenes.py' else 30); r = w.code(RUN % (OURS, args, f'{HERE}/{s}')); ok = r.startswith('Code executed') and 'Error' not in r and (not f or os.path.exists(f) and os.path.getmtime(f) >= t - 2)
                    if "didn't answer" in r and f:
                        # the server waits three minutes at most, a big scene takes longer: wait for the picture itself
                        fresh = lambda: os.path.exists(f) and os.path.getmtime(f) >= t
                        while not fresh() and w.blender.poll() is None and time.time() - t < (2400 if s == 'scenes.py' else 260): time.sleep(3)
                        ok = fresh(); time.sleep(4); w.close()
                except Exception as e: r = repr(e); ok = False; w.close()
                if dog: dog.over.set()
                if not ok and dog and dog.paused and pauses.setdefault((s, str(args)), 0) < 12: pauses[s, str(args)] += 1; print('paused by the system, again later:', os.path.basename(str(f)), flush=True); w.close(); q.put((s, args, f)); time.sleep(15); continue
                if not ok: w.close()
                if not ok and (s, str(args)) not in again_: again_.add((s, str(args))); q.put((s, args, f)); continue
                with lock:
                    done[0] += 1; print(f'{done[0]}/{n} {round(time.time() - t0)} s', 'ok' if ok else 'CHYBA', s, ' '.join(os.path.basename(x) for x in args), '' if ok else r[-600:], flush=True)
                    if not ok: bad.append(args)
        finally: w.close()
    ts = [threading.Thread(target=work, args=(FIRST_PORT + i,)) for i in range(int(val('--workers', 1)))]; [t.start() for t in ts]; [t.join() for t in ts]
    for d in (RENDERS, MODELS):
        for r, _, fs in os.walk(d):
            for f in fs:
                if f.endswith(('.webp', '.png', '.glb')): open(f'{r}/{f}.import', 'w').write('[remap]\n\nimporter="keep"\n')
    print('HOTOVO', n - len(bad), 'z', n, flush=True); sys.exit(1 if bad else 0)
if __name__ == '__main__': main()
