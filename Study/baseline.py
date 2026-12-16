"""Per-session summaries for the elbow steering study (standard library only).

Write baseline differences, descriptive steering fits and matched stance contrasts.
Count every formal trial for completion. Report endpoint accuracy, MT and movement
measures for completed trials only. Keep participant and dry-run strata separate.
"""
import csv
import math
import statistics
import sys
from collections import defaultdict
from pathlib import Path

BASELINE_METRICS = [
    'mt_s', 'mean_dev_m', 'crossings', 'max_head_back_m', 'max_shoulder_back_m',
    'outside_fraction', 'exit_inside', 'completed',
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

    cells, blocks = defaultdict(list), defaultdict(list)
    for row in all_rows:
        # Accept legacy logs without pooling their unannounced catch trials.
        if row['practice'] != '0' or row.get('probe', '0') != '0':
            continue
        if 'max_head_back_m' not in row:
            row['max_head_back_m'] = row.get('max_step_back_m', '')
        cells[tuple(row[k] for k in CELL_KEYS) + (row['condition'],)].append(row)
        blocks[tuple(row[k] for k in BLOCK_KEYS)].append(row)

    def finished(rows):
        return [r for r in rows if r['completed'] == '1']

    def metric(rows, name):
        return _avg(rows if name == 'completed' else finished(rows), name)

    def difference(a, b):
        return None if a is None or b is None else a - b

    def output(suffix):
        return path.with_name(path.stem + '_' + suffix + '.csv')

    with output('baseline').open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(CELL_KEYS + ['condition', 'n_trials', 'n_completed', 'baseline_trials',
                               'baseline_completed', 'metric', 'mean', 'baseline_mean', 'delta', 'change_pct'])
        for key, rows in sorted(cells.items()):
            if key[-1] == 'Baseline':
                continue
            base = cells.get(key[:-1] + ('Baseline',), [])
            for m in BASELINE_METRICS:
                a, b = metric(rows, m), metric(base, m)
                delta = difference(a, b)
                pct = 100.0 * delta / b if b and delta is not None and m in ('mt_s', 'mean_dev_m') else None
                w.writerow([*key, len(rows), len(finished(rows)), len(base), len(finished(base)), m, a, b, delta, pct])

    with output('steering').open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(BLOCK_KEYS + [
            'n_trials', 'n_completed', 'n_timeout', 'completion_rate', 'exit_inside_rate',
            'intercept_a_s', 'slope_b_s_per_id', 'r_squared', 'mean_mt_s', 'mean_dev_m',
            'mean_outside_fraction', 'near_mean_dev_m', 'far_mean_dev_m',
            'mean_time_in_zone_s', 'mean_dose_intensity_s', 'mean_max_head_back_m', 'mean_max_shoulder_back_m',
        ])
        for key, rows in sorted(blocks.items()):
            done = finished(rows)
            w.writerow([
                *key, len(rows), len(done), len(rows) - len(done), len(done) / len(rows), _avg(done, 'exit_inside'),
                *_ols_steering(done), _avg(done, 'mt_s'), _avg(done, 'mean_dev_m'), _avg(done, 'outside_fraction'),
                _avg(done, 'near_mean_dev_m'), _avg(done, 'far_mean_dev_m'), _avg(done, 'time_in_zone_s'),
                _avg(done, 'dose_intensity_s'), _avg(done, 'max_head_back_m'), _avg(done, 'max_shoulder_back_m'),
            ])

    with output('contrasts').open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(['participant', 'dry_run', 'width_m', 'direction', 'metric',
                    'wall_d', 'wall_t', 'free_d', 'free_t', 'wall_d_minus_t', 'free_d_minus_t',
                    'wall_minus_free_d_minus_t'])
        matched = {(p, dry, width, direction) for p, dry, _, width, direction, _ in cells}
        for p, dry, width, direction in sorted(matched):
            groups = [cells.get((p, dry, stance, width, direction, condition), [])
                      for stance in ('Wall', 'Free') for condition in ('Discomfort', 'Tactile')]
            for m in BASELINE_METRICS:
                values = [metric(rows, m) for rows in groups]
                wall, free = difference(*values[:2]), difference(*values[2:])
                w.writerow([p, dry, width, direction, m, *values, wall, free, difference(wall, free)])

    for suffix in ('baseline', 'steering', 'contrasts'):
        print(output(suffix))


if __name__ == '__main__':
    paths = [Path(x) for x in sys.argv[1:]] or list(
        (Path(__file__).resolve().parents[1] / '5_APIs/2_Unity_API/ElbowLogs').glob('study_*_trials.csv')
    )
    if not paths:
        sys.exit('No Unity study trials found. Pass a study_*_trials.csv path.')
    for p in paths:
        summarize(p)
