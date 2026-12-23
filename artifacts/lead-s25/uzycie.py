"""Zużycie limitów kont AI: tylko pola rate_limits z dzienników Codexa i komendy `usage` CLI. Nie czyta plików logowania."""
import glob, json, os, subprocess, time, collections
H = os.path.expanduser('~')
def tail(p, n=600_000):
    with open(p, 'rb') as f:
        f.seek(0, 2); f.seek(max(0, f.tell() - n)); return f.read().decode('utf8', 'replace').splitlines()
def find(o):
    if isinstance(o, dict):
        if isinstance(o.get('rate_limits'), dict): return o['rate_limits']
        for v in o.values():
            r = find(v)
            if r: return r
def when(t): return time.strftime('%d.%m %H:%M', time.localtime(t))
for home, name in (('.codex', 'Codex ula'), ('.codex-2', 'Codex matmaxalez94'), ('.codex-3', 'Codex info@communica.be')):
    best = None
    fs = sorted(glob.glob(f'{H}/{home}/sessions/2026/*/*/*.jsonl'), key=os.path.getmtime, reverse=True)[:12]
    for f in fs:
        for l in reversed(tail(f)):
            if '"rate_limits"' not in l: continue
            try: d = json.loads(l)
            except ValueError: continue
            r = find(d)
            if r and (best is None or d.get('timestamp', '') > best[0]): best = (d.get('timestamp', ''), r)
            if r: break
    if not best: print(f'{name}: brak odczytu'); continue
    out = []
    for k in ('primary', 'secondary'):
        w = best[1].get(k)
        if w:
            m = w.get('window_minutes') or 0
            r = w.get('resets_at'); r = when(r) if isinstance(r, (int, float)) else '?'
            out.append(f"{'5 h' if m <= 300 else 'tydzień' if m >= 10000 else f'{m} min'}: zużyte {w.get('used_percent')}% (reset {r})")
    extra = {k: v for k, v in best[1].items() if k not in ('primary', 'secondary') and v not in (None, '', {})}
    print(f"{name}: {'; '.join(out) or 'brak okien'} | odczyt {best[0][:16]}Z | {json.dumps(extra, ensure_ascii=False)[:260]}")
