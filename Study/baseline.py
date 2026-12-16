"""Offline analysis for Quest 3 + eTactileKit elbow steering sessions (standard library only).

Given one or more *_trials.csv files, writes three companion CSVs per input file:
  1. *_baseline.csv : per-cell delta and % change vs. Baseline (active completed trials)
  2. *_steering.csv : per-participant x stance x condition Steering Law OLS fit (MT = a + b * ID, R^2),
                      plus exposure (time_in_zone_s, dose_intensity_s) and near/far deviation
  3. *_probes.csv   : unannounced probe trials vs. matched (width, direction) active trials in the same block
"""
import csv
import math
import statistics
import sys
from collections import defaultdict
from pathlib import Path

BASELINE_METRICS = [
    'mt_s', 'mean_dev_m', 'crossings', 'max_step_back_m',
    'head_travel_m', 'mean_flexion_deg', 'time_in_zone_s', 'dose_intensity_s',
    'near_mean_dev_m', 'far_mean_dev_m',
]
CELL_KEYS = ['participant', 'dry_run', 'stance', 'width_m', 'direction']
BLOCK_KEYS = ['participant', 'dry_run', 'stance', 'condition']


def _finite_floats(rows, col):
    vals = []
    for r in rows:
        raw = r.get(col, '')
        if raw == '' or raw is None:
            continue
        try:
            v = float(raw)
            if math.isfinite(v):
                vals.append(v)
        except ValueError:
            pass
    return vals


def _avg(rows, col):
    vals = _finite_floats(rows, col)
    return statistics.mean(vals) if vals else None


def _ols_steering(rows):
    """Ordinary least squares fit for MT = a + b * ID."""
    pairs = []
    for r in rows:
        try:
            x = float(r.get('steering_id', 'nan'))
            y = float(r.get('mt_s', 'nan'))
            if math.isfinite(x) and math.isfinite(y):
                pairs.append((x, y))
        except ValueError:
            pass
    n = len(pairs)
    if n < 2:
        return None, None, None
    xs = [p[0] for p in pairs]
    ys = [p[1] for p in pairs]
    mx = statistics.mean(xs)
    my = statistics.mean(ys)
    sxx = sum((x - mx) ** 2 for x in xs)
    syy = sum((y - my) ** 2 for y in ys)
    if sxx <= 1e-12:
        return None, None, None
    sxy = sum((x - mx) * (y - my) for x, y in pairs)
    slope = sxy / sxx
    intercept = my - slope * mx
    r2 = (sxy ** 2) / (sxx * syy) if syy > 1e-12 else None
    return intercept, slope, r2


def summarize(path: Path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        all_rows = list(csv.DictReader(f))

    active_rows = [r for r in all_rows if r.get('practice') == '0' and r.get('probe') == '0' and r.get('completed') == '1']
    probe_rows = [r for r in all_rows if r.get('practice') == '0' and r.get('probe') == '1' and r.get('completed') == '1']

    # 1. Per-cell baseline comparison
    cell_groups = defaultdict(list)
    for r in active_rows:
        cell_groups[tuple(r[k] for k in CELL_KEYS) + (r['condition'],)].append(r)

    baseline_out = path.with_name(path.stem + '_baseline.csv')
    with baseline_out.open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(CELL_KEYS + ['condition', 'n', 'baseline_n', 'metric', 'mean', 'baseline_mean', 'delta', 'change_pct'])
        for key, rows in sorted(cell_groups.items()):
            if key[-1] == 'Baseline':
                continue
            base = cell_groups.get(key[:-1] + ('Baseline',), [])
            for m in BASELINE_METRICS:
                a, b = _avg(rows, m), _avg(base, m)
                delta = None if None in (a, b) else a - b
                pct = 100.0 * delta / b if b and delta is not None and m in ('mt_s', 'mean_dev_m') else None
                w.writerow([*key, len(rows), len(base), m, a, b, delta, pct])

    # 2. Steering Law fit (per participant x stance x condition)
    block_groups = defaultdict(list)
    for r in active_rows:
        block_groups[tuple(r[k] for k in BLOCK_KEYS)].append(r)

    steering_out = path.with_name(path.stem + '_steering.csv')
    with steering_out.open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(BLOCK_KEYS + [
            'n_trials', 'intercept_a_s', 'slope_b_s_per_id', 'index_of_performance_id_per_s', 'r_squared',
            'mean_mt_s', 'mean_dev_m', 'near_mean_dev_m', 'far_mean_dev_m',
            'mean_time_in_zone_s', 'mean_dose_intensity_s', 'mean_max_step_back_m',
        ])
        for key, rows in sorted(block_groups.items()):
            a, b, r2 = _ols_steering(rows)
            ip = (1.0 / b) if (b is not None and abs(b) > 1e-9) else None
            w.writerow([
                *key, len(rows), a, b, ip, r2,
                _avg(rows, 'mt_s'), _avg(rows, 'mean_dev_m'),
                _avg(rows, 'near_mean_dev_m'), _avg(rows, 'far_mean_dev_m'),
                _avg(rows, 'time_in_zone_s'), _avg(rows, 'dose_intensity_s'),
                _avg(rows, 'max_step_back_m'),
            ])

    # 3. Probe vs. matched active trials (expectation vs. active stimulation)
    probes_out = path.with_name(path.stem + '_probes.csv')
    with probes_out.open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow([
            'participant', 'dry_run', 'stance', 'condition', 'width_m', 'direction',
            'probe_n', 'active_n', 'baseline_n',
            'probe_mt_s', 'active_mt_s', 'baseline_mt_s', 'probe_minus_active_mt_s', 'probe_minus_baseline_mt_s',
            'probe_dev_m', 'active_dev_m', 'baseline_dev_m', 'probe_minus_active_dev_m', 'probe_minus_baseline_dev_m',
            'probe_max_step_back_m', 'active_max_step_back_m',
        ])
        probe_groups = defaultdict(list)
        for r in probe_rows:
            probe_groups[tuple(r[k] for k in CELL_KEYS) + (r['condition'],)].append(r)

        for key, prows in sorted(probe_groups.items()):
            arows = cell_groups.get(key, [])
            brows = cell_groups.get(key[:-1] + ('Baseline',), [])
            p_mt, a_mt, b_mt = _avg(prows, 'mt_s'), _avg(arows, 'mt_s'), _avg(brows, 'mt_s')
            p_dev, a_dev, b_dev = _avg(prows, 'mean_dev_m'), _avg(arows, 'mean_dev_m'), _avg(brows, 'mean_dev_m')
            w.writerow([
                key[0], key[1], key[2], key[5], key[3], key[4],
                len(prows), len(arows), len(brows),
                p_mt, a_mt, b_mt,
                None if None in (p_mt, a_mt) else p_mt - a_mt,
                None if None in (p_mt, b_mt) else p_mt - b_mt,
                p_dev, a_dev, b_dev,
                None if None in (p_dev, a_dev) else p_dev - a_dev,
                None if None in (p_dev, b_dev) else p_dev - b_dev,
                _avg(prows, 'max_step_back_m'), _avg(arows, 'max_step_back_m'),
            ])

    print(baseline_out)
    print(steering_out)
    print(probes_out)


if __name__ == '__main__':
    paths = [Path(x) for x in sys.argv[1:]] or list(
        (Path(__file__).resolve().parents[1] / '5_APIs/2_Unity_API/ElbowLogs').glob('study_*_trials.csv')
    )
    if not paths:
        sys.exit('No Unity study trials found. Pass a study_*_trials.csv path.')
    for p in paths:
        summarize(p)
