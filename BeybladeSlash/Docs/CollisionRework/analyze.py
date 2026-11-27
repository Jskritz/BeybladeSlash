import csv, math, sys, itertools
rows = list(csv.DictReader(open(sys.argv[1])))
groups = {}
for r in rows:
    groups.setdefault((r['scenario'], int(r['mode'])), []).append({k: (v if k == 'scenario' else float(v)) for k, v in r.items()})
sp = lambda r, p: math.hypot(r[p+'vx'], r[p+'vy'])
vec = lambda r, p: f"({r[p+'vx']:6.2f},{r[p+'vy']:6.2f}) |{sp(r,p):5.2f}|"
DAMP = 1/1.02
for (name, mode), g in sorted(groups.items(), key=lambda kv: (list(dict.fromkeys(r['scenario'] for r in rows)).index(kv[0][0]), kv[0][1])):
    tag = 'GAME  ' if mode == 0 else 'SOLVER'
    if name.startswith('solo'):
        if mode == 0:
            for th in (0.3, 0.05):
                s = next((r for r in g if sp(r, 'a') < th), None)
                print(f"{name}: below {th} u/s at " + (f"{s['step']*0.02:.2f}s" if s else "never"))
            print(f"{name}: start {sp(g[0],'a'):.2f}, 1s {sp(g[50],'a'):.2f}, 3s {sp(g[150],'a'):.2f}, end {sp(g[-1],'a'):.3f}")
        continue
    ev = None
    for i in range(1, len(g)):
        p, c = g[i-1], g[i]
        if any(c[x+'sim'] == 0 for x in 'ab') or any(math.hypot(c[x+'vx']-p[x+'vx']*DAMP, c[x+'vy']-p[x+'vy']*DAMP) > 0.15 for x in 'ab'):
            ev = i; break
    if ev is None:
        print(name, tag, 'no impact'); continue
    pre = g[ev-1]
    if g[ev]['asim'] == 0 or g[ev]['bsim'] == 0:
        j = next(k for k in range(ev, len(g)) if g[k]['asim'] and g[k]['bsim'])
        frozen = j - ev
        post = g[min(j+1, len(g)-1)]
    else:
        frozen = 0
        post = g[min(ev+2, len(g)-1)]
    tin = sp(pre,'a') + sp(pre,'b'); tout = sp(post,'a') + sp(post,'b')
    ke = lambda r: sp(r,'a')**2 + sp(r,'b')**2
    print(f"{name:17s} {tag} in  A{vec(pre,'a')} B{vec(pre,'b')}")
    print(f"{'':17s} {tag} out A{vec(post,'a')} B{vec(post,'b')}  speed kept {100*tout/tin:5.1f}%  energy {100*ke(post)/ke(pre):6.1f}%  frozen {frozen} steps  dmg A{100-g[-1]['adur']:.1f} B{100-g[-1]['bdur']:.1f}  aw={post['aw']:.0f} bw={post['bw']:.0f}")

print()
print("closest centre distance per run (solid colliders touch at 1.17)")
for (name, mode), g in groups.items():
    if name.startswith(('solo', 'wall')): continue
    d = min(math.hypot(r['ax']-r['bx'], r['ay']-r['by']) for r in g)
    print(f"  {name:17s} mode {int(mode)}: {d:.3f}")

print()
print("energy check: largest rise in total energy between moving samples (a pause is skipped over)")
for (name, mode), g in groups.items():
    if mode != 0: continue
    e = [sp(r,'a')**2 + sp(r,'b')**2 for r in g if r['asim'] and r['bsim']]
    rise = max([e[i] - e[i-1] for i in range(1, len(e))] + [0])
    last = g[-1]
    print(f"  {name:17s} rise {rise:8.3f}   end speeds {sp(last,'a'):5.2f} {sp(last,'b'):5.2f}")
