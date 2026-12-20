"""Pomocnik lidera (20.12, właściciel: pobierać więcej naraz) dla codex-etap3-dane-s25.
Pobiera arkusze NMT z tej samej listy co fetch_s25.py, ale OD KOŃCA, 12 wątków.
Nie zapisuje manifestu — fetch_s25.py po dojściu do istniejącego pliku tylko liczy SHA i dopisuje go.
Plik tymczasowy .part-helper, potem atomowe os.replace na docelową nazwę.
Uruchomienie: cwd = D:/kamion-wt/codex-etap3-dane-s25, PYTHONPATH=tools/worldgen/ktl
"""
import os, sys, datetime
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import requests
import fetch_s25 as f

LOG = Path(r'C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\fetch_helper.log')

def log(*a):
    line = ' '.join(map(str, (datetime.datetime.now().isoformat(timespec='seconds'), *a)))
    print(line, flush=True)
    with LOG.open('a', encoding='utf8') as h: print(line, file=h)

def get(pair):
    k, url = pair
    try:
        assert url.startswith('https://opendata.geoportal.gov.pl/')
        folder = f.raw / 'ktl-s25'; folder.mkdir(parents=True, exist_ok=True)
        dst = folder / url.split('/')[-1]
        if dst.exists(): return k, 'jest'
        tmp = dst.with_suffix(dst.suffix + '.part-helper')
        with requests.get(url, stream=True, timeout=90) as r:
            r.raise_for_status()
            with tmp.open('wb') as h:
                for chunk in r.iter_content(1048576): h.write(chunk)
        if dst.exists(): tmp.unlink(missing_ok=True); return k, 'jest'
        os.replace(tmp, dst)
        return k, dst.stat().st_size
    except Exception as ex:
        return k, f'ERROR {ex!r}'

if __name__ == '__main__':
    keys = [l.split(',')[0] for l in (f.out / 'before.csv').read_text().splitlines()]
    f.nmt = {k[4:] for k in keys if k.startswith('nmt:')}  # index() czyta globalne nmt z __main__ fetch_s25
    jobs = f.index()
    order = sorted(jobs.items(), reverse=True)
    if "random" in sys.argv:
        import random; random.Random(int(os.environ.get("SEED","7"))).shuffle(order)
    todo = [(k, u) for k, u in order
            if not (f.raw / 'ktl-s25' / u.split('/')[-1]).exists()]
    log('start', len(todo), 'do pobrania (od końca)')
    n = 0
    with ThreadPoolExecutor(int(os.environ.get("THREADS", "12"))) as pool:
        for k, res in pool.map(get, todo):
            n += 1
            if isinstance(res, str) and res.startswith('ERROR'): log(k, res)
            elif n % 25 == 0: log(n, '/', len(todo), k, res)
    log('koniec', n)
