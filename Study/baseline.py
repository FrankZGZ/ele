"""One Unity session per input CSV. Excludes practice, probes and timeouts."""
import csv
import math
import statistics
import sys
from pathlib import Path
from collections import defaultdict

metrics = ['mt_s','mean_dev_m','crossings','max_step_back_m','head_travel_m','mean_flexion_deg']
keys = ['participant','dry_run','stance','width_m','direction']
def summarize(path):
    groups = defaultdict(list)
    with path.open(encoding='utf-8-sig',newline='') as f:
        for row in csv.DictReader(f):
            if row['practice']=='0' and row['probe']=='0' and row['completed']=='1':
                groups[tuple(row[k] for k in keys)+(row['condition'],)].append(row)
    def avg(rows,k):
        data=[float(r[k]) for r in rows if math.isfinite(float(r[k]))]
        return statistics.mean(data) if data else None
    output=path.with_name(path.stem+'_baseline.csv')
    with output.open('w',encoding='utf-8',newline='') as f:
        w=csv.writer(f)
        w.writerow(keys+['condition','n','baseline_n','metric','mean','baseline_mean','delta','change_pct'])
        for key,rows in sorted(groups.items()):
            if key[-1]=='Baseline': continue
            base=groups.get(key[:-1]+('Baseline',),[])
            for k in metrics:
                a,b=avg(rows,k),avg(base,k)
                delta=None if None in (a,b) else a-b
                pct=100*delta/b if b and delta is not None and k in ('mt_s','mean_dev_m') else None
                w.writerow([*key,len(rows),len(base),k,a,b,delta,pct])
    print(output)
if __name__=='__main__':
    paths=[Path(x) for x in sys.argv[1:]] or list((Path(__file__).resolve().parents[1]/'5_APIs/2_Unity_API/ElbowLogs').glob('study_*_trials.csv'))
    if not paths: sys.exit('No Unity study trials found. Pass a study_*_trials.csv path.')
    for path in paths: summarize(path)
