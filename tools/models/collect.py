"""How a person differs from the average of all measured people goes to faces.json: python3 collect.py <work folder with shape.npz and targets.json>.
Only the difference counts. The point finder sees a drawn head a little differently than a photograph, so bending the model until its
points agree would repeat that error on every face and turn it into a caricature; the mean of hundreds of people is the plain head itself.
Only measured numbers are kept, never pictures."""
import sys, os, json, numpy as np; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import likeness as K
W = sys.argv[1]; GAIN = float(os.environ.get('GAIN', 1.2)); s = K.Shape.load(W + '/shape.npz'); T = json.load(open(W + '/targets.json')); P = np.array([g['points'] for g in T.values()])
# one picture tells the depth badly, above all along the jaw; and the finder is shy about wide and narrow jaws
D = P - np.median(P, 0); depth = np.full(K.N, .55); depth[:17] = .35; D[:, :, 1] *= depth; wide = np.full(K.N, GAIN); wide[:17] = GAIN * 1.35; D[:, :, [0, 2]] *= wide[:, None]; D = np.clip(D, -1.5, 1.5)
# the average man of these photographs is a little fuller below the cheekbones than the plain head
full = np.array([0, .05, .15, .30, .38, .36, .22, .08, 0]); D[:, :9, 0] -= full; D[:, 8:17, 0] += full[::-1]
U = np.array([[np.nan if a is None else a for a in g['outline']] for g in T.values()]).reshape(len(T), 5, 2); U[(U < 5.5)] = np.nan; U = U - np.nanmedian(U, axis=(0, 2))[:, None]; U[np.abs(U) > 2.5] = np.nan; n = (~np.isnan(U)).sum(2); up = np.where(n > 0, np.nansum(U, 2) / np.maximum(n, 1), 0)
r = np.array([g['open'] for g in T.values()]); r = r / np.median(r); out = {'_': s.X.round(2).tolist()}
for (f, g), d, u, o in zip(sorted(T.items()), D[np.argsort(list(T))], up[np.argsort(list(T))], r[np.argsort(list(T))]):
    out[f] = dict(yaw=g['yaw'], open=round(float(np.clip(1.05 * o ** 1.6, .74, 1.32)), 2), pitch=round(float(np.clip(g['pitch'] * .5, -5, 6)), 1), roll=round(float(np.clip(g['roll'] * .5, -5, 5)), 1), move=np.round(d, 2).tolist(), up=np.round(u, 2).tolist())
json.dump(out, open(os.environ.get('OUT', HERE + '/faces.json'), 'w'), separators=(',', ':')); print(len(out) - 1, 'faces, spread cm', D.std(0).mean(0).round(2), 'top', up.std(0).round(2))
