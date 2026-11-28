"""Converts the animation workspace's citizen retargets (GLB) into Picasso emote tracks (PicassoEmoteTrack JSON):
each mapped bone's model-space turn from the bind pose in s&box's model space, and the pelvis's move in inches.
Usage: make_tracks.py <bind.txt> <out.csx> <id>=<file.glb> ...  (bind.txt: the engine's citizen bones, local TRS)."""
import sys, json, numpy as np
sys.path.insert(0, __file__.rsplit('/', 1)[0]); from glb import load, acc
FPS = 10
BONES = ["pelvis","spine_0","spine_1","spine_2","neck_0","head","clavicle_L","arm_upper_L","arm_lower_L","hand_L","clavicle_R","arm_upper_R","arm_lower_R","hand_R","leg_upper_L","leg_lower_L","ankle_L","ball_L","leg_upper_R","leg_lower_R","ankle_R","ball_R"]

def qm(q):
    x,y,z,w = q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def mq(m):
    t = np.trace(m)
    if t > 0:
        s = np.sqrt(t+1)*2; return np.array([(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,0.25*s])
    i = int(np.argmax([m[0,0],m[1,1],m[2,2]]))
    if i == 0:
        s = np.sqrt(1+m[0,0]-m[1,1]-m[2,2])*2; return np.array([0.25*s,(m[0,1]+m[1,0])/s,(m[0,2]+m[2,0])/s,(m[2,1]-m[1,2])/s])
    if i == 1:
        s = np.sqrt(1+m[1,1]-m[0,0]-m[2,2])*2; return np.array([(m[0,1]+m[1,0])/s,0.25*s,(m[1,2]+m[2,1])/s,(m[0,2]-m[2,0])/s])
    s = np.sqrt(1+m[2,2]-m[0,0]-m[1,1])*2; return np.array([(m[0,2]+m[2,0])/s,(m[1,2]+m[2,1])/s,0.25*s,(m[1,0]-m[0,1])/s])

def engine_bind(path):
    rows = {}
    for line in open(path):
        p = line.split()
        if len(p) == 9: rows[p[0]] = (np.array(list(map(float,p[1:4]))), np.array(list(map(float,p[4:8]))), p[8])
    # Model space already (Model.GetBoneTransform)
    out = {n: (t, qm(q)) for n, (t, q, _) in rows.items()}
    return out

class Glb:
    def __init__(self, path):
        self.j, self.b = load(path); N = self.j['nodes']
        self.names = [n.get('name') for n in N]; self.par = {}
        for i, n in enumerate(N):
            for c in n.get('children', []): self.par[c] = i
        self.arm = self.names.index('Armature')
        self.tracks = {}
        an = self.j['animations'][0]
        for ch in an['channels']:
            s = an['samplers'][ch['sampler']]
            self.tracks[(ch['target']['node'], ch['target']['path'])] = (acc(self.j,self.b,s['input'])[:,0], acc(self.j,self.b,s['output']))
        self.seconds = max(t[0][-1] for t in self.tracks.values())
    def local(self, i, time):
        n = self.j['nodes'][i]
        t = np.array(n.get('translation',[0,0,0])); q = np.array(n.get('rotation',[0,0,0,1]))
        if time is not None:
            if (i,'translation') in self.tracks:
                ts, v = self.tracks[(i,'translation')]; t = np.array([np.interp(time, ts, v[:,k]) for k in range(3)])
            if (i,'rotation') in self.tracks:
                ts, v = self.tracks[(i,'rotation')]
                k = np.searchsorted(ts, time); k = min(max(k,1),len(ts)-1); a, b = v[k-1], v[k]
                f = 0 if ts[k]==ts[k-1] else np.clip((time-ts[k-1])/(ts[k]-ts[k-1]),0,1)
                if np.dot(a,b) < 0: b = -b
                q = a*(1-f)+b*f; q = q/np.linalg.norm(q)
        return t, qm(q)
    def model(self, name, time):
        i = self.names.index(name); t, R = self.local(i, time)
        while self.par.get(i, self.arm) != self.arm:
            i = self.par[i]; pt, pR = self.local(i, time); t = pt + pR @ t; R = pR @ R
        return t, R

def basis(g, eng):
    A = np.array([g.model(n, None)[0] for n in BONES]); B = np.array([eng[n][0] for n in BONES])
    a0, b0 = A.mean(0), B.mean(0); A0, B0 = A-a0, B-b0
    scale = np.sqrt((B0**2).sum()/(A0**2).sum())
    U, S, Vt = np.linalg.svd(B0.T @ A0)   # best orthogonal C (reflection allowed): B0 ≈ scale C A0
    C = U @ Vt
    err = np.abs(scale*(A0 @ C.T) - B0).max()
    return C, scale, err

def track(path, eng):
    g = Glb(path); C, scale, err = basis(g, eng)
    rest = {n: g.model(n, None) for n in BONES}
    frames = int(round(g.seconds*FPS)) + 1
    Q = []; P = []; first = None
    for f in range(frames):
        time = min(f/FPS, g.seconds)
        for n in BONES:
            t, R = g.model(n, time)
            T = C @ (R @ rest[n][1].T) @ C.T
            q = mq(T); q = q/np.linalg.norm(q)
            Q += [round(float(v),3) for v in q]
        move = scale * (C @ (g.model('pelvis', time)[0] - rest['pelvis'][0]))
        if first is None: first = move.copy()
        move[0] -= first[0]; move[1] -= first[1]
        P += [round(float(v),2) for v in move]
    return {"Fps": FPS, "Bones": BONES, "Q": Q, "P": P}, (np.linalg.det(C), scale, err, frames)

if __name__ == '__main__':
    eng = engine_bind(sys.argv[1]); texts = {}
    for arg in sys.argv[3:]:
        id_, path = arg.split('=')
        data, info = track(path, eng); print(id_, 'det %.2f scale %.4f fit %.2f in, %d frames' % info)
        texts[id_] = json.dumps(data, separators=(',',':'))
    out = ['/// <summary>Picasso\'s recorded emotes as JSON (<see cref="PicassoEmoteTrack"/>), made by Tools/PicassoEmotes/make_tracks.py', '/// from the animation workspace\'s retargets onto the citizen. Generated: don\'t edit by hand.</summary>',
           'public static class PicassoEmoteTracks', '{', '\t/// <summary>The recording <paramref name="id"/>, "" for none.</summary>', '\tpublic static string Text( string id )', '\t{']
    for id_, text in texts.items(): out.append('\t\tif ( id == "%s" ) return "%s";' % (id_, text.replace('"', '\\"')))
    out += ['\t\treturn "";', '\t}', '}']
    open(sys.argv[2], 'w').write('\n'.join(out) + '\n')
