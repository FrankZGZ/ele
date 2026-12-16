"""Synthetic sessions only. Run with python3 -m unittest discover -s Study."""
import csv
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from baseline import summarize


class StudySummaryTest(unittest.TestCase):
    def test_differences_and_missing_data(self):
        with TemporaryDirectory() as folder:
            path = Path(folder) / 'example_trials.csv'
            with path.open('w', newline='') as f:
                out = csv.writer(f)
                out.writerow('participant dry_run stance condition practice width_m direction completed mt_s steering_id exit_inside'.split())
                for stance, delay in [('Wall', 2), ('Free', 1)]:
                    for cond in ['Baseline', 'Tactile', 'Discomfort']:
                        for width in [.02, .04, .08]:
                            for direction in ['push', 'pull']:
                                for rep in range(2):
                                    duration = 1 + .1 * .25 / width + (delay if cond == 'Discomfort' else 0)
                                    done = not (stance == 'Wall' and cond == 'Discomfort' and width == .02 and direction == 'pull')
                                    out.writerow(['P01', 1, stance, cond, 0, width, direction, int(done),
                                                  duration if done else 30, .25 / width, rep if done else ''])
                out.writerow(['P01', 1, 'Wall', '', 1, .02, 'pull', 1, 99, 12.5, 1])
                out.writerow(['P01', 0, 'Wall', 'Tactile', 0, .02, 'pull', 0, 30, 12.5, ''])
            summarize(path)

            def read(suffix):
                with path.with_name('example_trials_' + suffix + '.csv').open(newline='') as f:
                    return list(csv.DictReader(f))

            blocks = read('steering')
            self.assertEqual(len(blocks), 7)
            wall_d = next(r for r in blocks if r['stance'] == 'Wall' and r['condition'] == 'Discomfort')
            self.assertEqual((wall_d['n_trials'], wall_d['n_completed'], wall_d['n_timeout']), ('12', '10', '2'))
            self.assertAlmostEqual(float(wall_d['slope_b_s_per_id']), .1)
            self.assertEqual(float(wall_d['exit_inside_rate']), .5)
            self.assertEqual(next(r for r in blocks if r['dry_run'] == '0')['mean_mt_s'], '')
            mt = {(r['width_m'], r['direction']): r['wall_minus_free_d_minus_t']
                  for r in read('contrasts') if r['metric'] == 'mt_s' and r['dry_run'] == '1'}
            self.assertEqual(mt[('0.02', 'pull')], '')
            self.assertEqual(float(mt[('0.04', 'push')]), 1)
            self.assertTrue(read('baseline'))


if __name__ == '__main__':
    unittest.main()
