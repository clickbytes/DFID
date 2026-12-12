"""Check the large-exposure limit and replay the RatePair transfer experiment."""
import csv
from pathlib import Path
import sys

import numpy as np
from scipy.optimize import brentq

from audit import audit_draws, band_masses, verify_hashes
from budget_audit import exposure_model
from compare import limits
from policy_audit import observe

N = 16384
MARGIN = .005637689664655
TAIL = .025 / (22 * 6 * 5)


def conditions():
    for minutes in (90, 105):
        yield minutes, 0
        for d in (.0025, .005, .01, .02, .05):
            yield minutes, d
            yield minutes, -d


def model(cell, scale, d):
    # The budget helper expresses residuals in multiples of the F076 stress.
    return exposure_model(cell, scale, scale, d / .05)


def population(cell, d):
    counts = model(cell, 1, d)
    net = counts[:, 0] / 624 - counts[:, 6] / 537
    response = (net[:, 0] - net[:, 1]) / net.sum(1)
    assert np.max(np.abs(response)) < 1
    return response[1] - response[0]


def check_limit():
    tie = 2 * (.5231715368754433 - .5223841360560195)
    gap = 2 * (.5459493733411747 - .5223841360560195)
    for k, x in enumerate((0, .1, -.1)):
        def bias(d):
            return 2 * (3 + 1/3) * (band_masses(x, 2)[0] - band_masses(x+d, 2)[0])

        minus = brentq(lambda d: tie + bias(d) + MARGIN, -.05, 0, xtol=1e-15)
        plus = brentq(lambda d: tie + bias(d) - MARGIN, 0, .05, xtol=1e-15)
        for start in (9+3*k, 18+3*k):
            for d in [minus, plus] + [v for t, v in conditions() if t == 90]:
                observed = np.array([population(start+j, d) for j in range(3)])
                expected = np.array([gap, -gap, tie]) + bias(d)
                np.testing.assert_allclose(observed, expected, atol=1e-12, rtol=0)
                assert observed[0] > MARGIN and observed[1] < -MARGIN
            assert abs(population(start+2, minus) + MARGIN) < 1e-12
            assert abs(population(start+2, plus) - MARGIN) < 1e-12
        print("x, negative edge, positive edge, bias at -0.05 and +0.05",
              x, *(f"{v:.10f}" for v in (minus, plus, bias(-.05), bias(.05))))


def audit(root):
    verify_hashes(root)
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("plan", "u1"), ("result", "u1")])
    data = root / "transfer.bin"
    assert data.stat().st_size == dtype.itemsize * 22 * 18 * N
    samples = np.memmap(data, dtype, "r", shape=(22, 18, N))
    with (root / "transfer.csv").open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 22 * 18
    diag = []
    counts = np.zeros((22, 6, 3, 3), dtype=int)
    for phase, (minutes, d) in enumerate(conditions()):
        scale = (minutes*60 - 30) / 3570
        assert abs(scale*(624*4 + 537*2) + 30 - minutes*60) < 1e-8
        for cell, block in enumerate(samples[phase], 9):
            y = block["inputs"]
            diag.append(audit_draws(y, cell, f"transfer{phase}", model=model(cell, scale, d)))
            rate = y[:, :, 6].sum(2) / (537*scale)
            diff = rate[:, 0] - rate[:, 1]
            plans = np.select([diff > 12.5, diff < -12.5], [8, 13], default=1)
            np.testing.assert_array_equal(plans, block["plan"])
            results = np.full(N, -1)
            for code in np.unique(plans):
                which = plans == code
                actions = divmod(int(code), 4)
                results[which] = observe(y[which], actions, scale, scale)[2]
            np.testing.assert_array_equal(results, block["result"])
            unknown, a, b = np.bincount(results, minlength=3)
            counts[phase, (cell-9)//3, cell % 3] = a, b, unknown
            expected = [phase, minutes, d, cell, a, b, unknown]
            assert list(rows[phase*18+cell-9].values()) == list(map(str, expected))
    z, zv = np.max(diag, axis=0)
    print(f"PASS {samples.size:,} sessions and plans, maximum scores {z:.4f} and {zv:.4f}")
    assert z < 5.5 and zv < 5.5
    return counts


def report(counts, path):
    with path.open("x") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["phase", "setting", "metric", "count", "total", "rate", "lower", "upper"])
        for phase, (minutes, d) in enumerate(conditions()):
            a, b, tie = counts[phase].transpose(1, 0, 2)
            events = np.column_stack([a[:, 0], b[:, 1], a[:, 1], b[:, 0], N-tie[:, 2]])
            lo, hi = limits(events, N, TAIL)
            for j, k in np.ndindex(events.shape):
                metric = ["correctA", "correctB", "wrongA", "wrongB", "winnerOnTie"][k]
                writer.writerow([phase, j, metric, events[j, k], N, events[j, k]/N, lo[j, k], hi[j, k]])
            passes = lo[:, :2].min() >= .8 and hi[:, 2:].max() <= .05
            fails = hi[:, :2].min() < .8 or lo[:, 2:].max() > .05
            status = "pass" if passes else "excluded" if fails else "unresolved"
            values = [events[:, :2].min()/N, lo[:, :2].min(), hi[:, :2].min(),
                      events[:, 4].max()/N, lo[:, 4].max(), hi[:, 4].max(), hi[:, 2:4].max()]
            print(phase, minutes, d, status, *(f"{100*v:.3f}" for v in values))


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    check_limit()
    if len(sys.argv) == 3:
        report(audit(Path(sys.argv[1])), Path(sys.argv[2]))
    elif len(sys.argv) != 1:
        raise SystemExit("Expected no arguments or RUN_DIR NEW_CSV")
