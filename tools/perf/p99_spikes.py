"""ADR 0177: frame-spike breakdown of A16 drives (p50/p95/p99, frames > 40/45/50/60 ms, spike times).

Arguments: gate3 timestamps (artifacts/gate3/<ts>/RFGL34SJYDZ/drive/frametimes.csv), run directories that contain
frametimes.csv (tools/perf/phone-p99.ps1 output) or CSV paths. The window starts 25 s after the first frame (load),
as in device-metrics.ps1. Spike neighbors are adjacent rows in the full CSV, including warm-up, and are shown in ms
or as `n/a` when absent. An empty analysis window is reported as `n=0`. `--summary` prints one line per run only.
Timing columns are located by name. A missing or duplicate timing column rejects that CSV;
`--summary` requires only t_s and frame_ms.
Invalid t_s anywhere, or invalid frame_ms in the window or next to a spike, rejects that CSV in either mode.
The batch continues and exits 1.
CPU and GPU times are read only for displayed spikes. Invalid times are shown as `n/a` and diagnosed
on stderr. The report and batch continue, with exit status 1.
If logcat.txt sits next to the CSV, [SPIKE] lines
(spike_probe 1) are summarised: count, how many had a GC, positions.
"""
import csv, os, re, sys
import numpy as np

BASE = r'C:\Users\matma\Documents\Claude\kamion\artifacts\gate3'
FRAME_FIELDS = ("t_s", "frame_ms")
HARDWARE_FIELDS = ("cpu_main_ms", "gpu_ms")


def resolve(a):
    if os.path.isfile(a):
        return a
    if os.path.isdir(a):
        for p in (os.path.join(a, 'frametimes.csv'), os.path.join(a, 'drive', 'frametimes.csv')):
            if os.path.isfile(p):
                return p
    return os.path.join(BASE, a, 'RFGL34SJYDZ', 'drive', 'frametimes.csv')


def parse_number(value):
    try:
        return float(value)
    except ValueError:
        return np.nan


def timing_columns(path, header, fields):
    columns = {}
    for field in fields:
        count = header.count(field)
        if count != 1:
            problem = "missing" if count == 0 else "duplicate"
            print(f"{path}: {problem} CSV field {field!r}", file=sys.stderr)
            return None
        columns[field] = header.index(field)
    return columns


def read_cell(row, column):
    return row[column] if column < len(row) else ''


def main(argv):
    summary = '--summary' in argv
    args = [a for a in argv if a != '--summary']
    fields = FRAME_FIELDS if summary else FRAME_FIELDS + HARDWARE_FIELDS
    status = 0
    for a in args:
        p = resolve(a)
        rows = []
        line_numbers = []
        with open(p, encoding='utf-8-sig', newline='') as file:
            reader = csv.reader(file)
            columns = timing_columns(p, next(reader, []), fields)
            if columns is None:
                status = 1
                continue
            line_number = reader.line_num + 1
            for row in reader:
                rows.append(row)
                line_numbers.append(line_number)
                line_number = reader.line_num + 1
        time_fields = [read_cell(row, columns["t_s"]) for row in rows]
        t = np.array([parse_number(value) for value in time_fields])
        invalid = np.flatnonzero(~np.isfinite(t))
        if invalid.size:
            i = invalid[0]
            print(f"{p}:{line_numbers[i]}: t_s must be a finite number "
                  f"(got {time_fields[i]!r})", file=sys.stderr)
            status = 1
            continue

        frame_fields = [read_cell(row, columns["frame_ms"]) for row in rows]
        f = np.array([parse_number(value) for value in frame_fields])
        t0 = t[0] if rows else 0.0
        m = t >= t0 + 25
        spikes = m & (f > 40)
        required = m.copy()
        required[:-1] |= spikes[1:]
        required[1:] |= spikes[:-1]
        invalid = np.flatnonzero(required & (~np.isfinite(f) | (f < 0)))
        if invalid.size:
            i = invalid[0]
            print(f"{p}:{line_numbers[i]}: frame_ms must be a finite non-negative number "
                  f"(got {frame_fields[i]!r})", file=sys.stderr)
            status = 1
            continue

        tw, fw = t[m], f[m]
        n = len(fw)
        line = f"{a}: n={n}"
        if n:
            line += (f" p50={np.percentile(fw,50):.2f} p95={np.percentile(fw,95):.2f} p99={np.percentile(fw,99):.2f} "
                     f">40:{(fw>40).sum()} >45:{(fw>45).sum()} >50:{(fw>50).sum()} >60:{(fw>60).sum()} "
                     f">40 in 25-40s:{((fw>40)&(tw-t0<40)).sum()} 1%rank={int(n*0.01)}")
        else:
            line += " (no frames after warm-up)"
        print(line)
        lc = os.path.join(os.path.dirname(p), 'logcat.txt')
        if os.path.isfile(lc):
            sp = [l for l in open(lc, encoding='utf-8', errors='replace') if '[SPIKE] t=' in l]
            gc = sum(1 for l in sp if ' gc=1 ' in l)
            print(f"  [SPIKE] lines={len(sp)} with_gc={gc}")
            if not summary:
                for l in sp:
                    mm = re.search(r'\[SPIKE\] (.*)', l)
                    print('   ', mm.group(1)[:200] if mm else l.strip()[:200])
        if summary or not n:
            continue
        srt = np.sort(fw)[::-1]
        print(f"  top25={np.round(srt[:25],1).tolist()}")
        idx = np.flatnonzero(spikes)
        print("  spikes (t_rel, frame, cpu, gpu):")
        for i in idx:
            row = rows[i]
            hardware_times = []
            for field in HARDWARE_FIELDS:
                raw = read_cell(row, columns[field])
                value = parse_number(raw)
                if np.isfinite(value) and value >= 0:
                    hardware_times.append(f"{value:.1f}")
                else:
                    print(f"{p}:{line_numbers[i]}: {field} must be a finite non-negative number "
                          f"(got {raw!r})", file=sys.stderr)
                    hardware_times.append("n/a")
                    status = 1
            cpu_ms, gpu_ms = hardware_times
            prev_ms = f"{f[i - 1]:.1f}" if i > 0 else "n/a"
            next_ms = f"{f[i + 1]:.1f}" if i + 1 < len(f) else "n/a"
            print(f"   {t[i]-t0:7.2f} {f[i]:6.1f} cpu {cpu_ms:>6} gpu {gpu_ms:>6}  prev {prev_ms} next {next_ms}")
        if len(idx) > 1:
            print("  intervals:", np.round(np.diff(t[idx]), 2).tolist())
    return status


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
