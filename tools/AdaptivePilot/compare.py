"""Paired policy summaries. Input counts are checked by policy_audit.py."""
import csv
from pathlib import Path
import sys

import numpy as np
from scipy.stats import beta

from policy_audit import LEARNERS, METHODS, PAIRS
from audit import ORDERS


def load(path, n):
    with path.open() as f:
        rows = list(csv.DictReader(f))
    assert [(int(row["cell"]), row["order"], row["policy"]) for row in rows] == [
        (cell, ORDERS[cell % 3], method) for cell in range(27) for method in METHODS]
    counts = np.array([[int(row[label]) for label in ("a", "b", "unknown")] for row in rows])
    assert np.min(counts) >= 0 and np.all(counts.sum(1) == n)
    counts = counts.reshape(9, 3, len(METHODS), 3)
    correct = np.stack([counts[:, 0, :, 0], counts[:, 1, :, 1]], axis=1)
    wrong = np.stack([counts[:, 0, :, 1], counts[:, 1, :, 0]], axis=1)
    ties = n-counts[:, 2, :, 2]
    return correct, wrong, ties


def read_trace(path, n):
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("decisions", "u1", (len(METHODS), 2))])
    assert path.stat().st_size == dtype.itemsize*n*27
    return np.memmap(path, dtype, "r", shape=(27, n))["decisions"]


def select(root):
    n = 4096
    correct, wrong, ties = load(root / "select.csv", n)
    eligible = (wrong.max((0, 1)) <= .05*n) & (ties.max(0) <= .05*n)
    worst = correct.min((0, 1))
    print("policy,min_correct,mean_correct,max_wrong,max_tie_winner")
    for i, method in enumerate(METHODS):
        rates = [worst[i], correct[:, :, i].mean(), wrong[:, :, i].max(), ties[:, i].max()]
        print(method, *(f"{value*100/n:.4f}" for value in rates), sep=",")
    for name, candidates in [("primary baseline", METHODS[:-len(LEARNERS)]),
                             ("fixed four", METHODS[:3]), ("fixed six", PAIRS)]:
        idx = [METHODS.index(p) for p in candidates]
        best = max((i for i in idx if eligible[i]), key=lambda i: worst[i])
        print(name, METHODS[best], worst[best])
    trace = read_trace(root / "select.bin", n)
    for left, right in [("RateSplit", "LearnedSplit"), ("RatePair", "LearnedPair"),
                        ("RatePair", "Variance"), ("Myopic", "MonteCarlo")]:
        difference = trace[:, :, METHODS.index(left)] != trace[:, :, METHODS.index(right)]
        print(left, right, "different plans and outcomes", *difference.sum(axis=(0, 1)))


PRIMARY = ["Equal", "RatePair", "Myopic", "MonteCarlo"]
PAIRED = list(zip(PRIMARY[1:], PRIMARY[:-1]))
TAIL = .025 / (4*2*9*5 + 3*36*2)


def limits(x, n, tail=TAIL):
    # Two-sided simultaneous bounds. Avoid evaluating beta at zero shape.
    x = np.asarray(x)
    lo = beta.ppf(tail, np.maximum(x, 1), n+1-x)
    hi = beta.isf(tail, x+1, np.maximum(n-x, 1))
    return np.where(x == 0, 0, lo), np.where(x == n, 1, hi)


def assessment(root, report):
    n = 32768
    indices = [METHODS.index(m) for m in PRIMARY]
    verdict = True
    with report.open("x") as f:
        out = csv.writer(f, lineterminator="\n")
        out.writerow(["phase", "setting", "metric", "policy", "count", "opposite",
                      "total", "rate", "lower", "upper"])
        for phase in ["assess", "wide"]:
            correct, wrong, ties = load(root / f"{phase}.csv", n)
            trace = read_trace(root / f"{phase}.bin", n)
            print(phase, "minimum correct, lower bound, maximum wrong and tie upper bounds")
            for method, i in zip(PRIMARY, indices, strict=True):
                rates = np.column_stack([correct[:, :, i], wrong[:, :, i], ties[:, i]])
                lo, hi = limits(rates, n)
                for k, label in enumerate(["correctA", "correctB", "wrongA", "wrongB", "winnerOnTie"]):
                    for j in range(9):
                        out.writerow([phase, j, label, method, rates[j, k], "", n,
                                      rates[j, k]/n, lo[j, k], hi[j, k]])
                succeeds = lo[:, :2].min() >= .80 and hi[:, 2:].max() <= .05
                if method == "MonteCarlo":
                    verdict &= succeeds
                print(method, *(round(x*100, 4) for x in [rates[:, :2].min()/n, lo[:, :2].min(),
                      hi[:, 2:4].max(), hi[:, 4].max()]), "passes", bool(succeeds))
            for method, reference in PAIRED:
                i, k = METHODS.index(method), METHODS.index(reference)
                delta = (correct[:, :, i].min(axis=1)-correct[:, :, k].min(axis=1)) / n
                gains, losses = np.zeros((2, 9, 2), dtype=int)
                for group in range(9):
                    for order in range(2):
                        decision = trace[3*group+order, :, :, 1]
                        x, y = decision[:, i] == 1+order, decision[:, k] == 1+order
                        gains[group, order] = np.count_nonzero(x & ~y)
                        losses[group, order] = np.count_nonzero(y & ~x)
                np.testing.assert_array_equal(gains-losses, correct[:, :, i]-correct[:, :, k])
                gain_lo, gain_hi = limits(gains, n)
                loss_lo, loss_hi = limits(losses, n)
                lo, hi = gain_lo - loss_hi, gain_hi - loss_lo
                pair = f"{method}-{reference}"
                for j in range(9):
                    for a in range(2):
                        g, l = gains[j, a], losses[j, a]
                        out.writerow([phase, j, "change" + "AB"[a], pair, g, l, n,
                                      (g-l)/n, lo[j, a], hi[j, a]])
                    out.writerow([phase, j, "changeMinimum", pair, "", "", n, delta[j],
                                  lo[j].min(), hi[j].max()])
                if method == "MonteCarlo":
                    verdict &= lo.min() > 0
                print(pair, "minima differences (pp)", np.round(100*delta, 3).tolist(),
                      "settings with positive lower bound", int((lo.min(axis=1) > 0).sum()))
    print("Adopt MonteCarlo:", bool(verdict))


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    if len(sys.argv) == 2:
        select(Path(sys.argv[1]))
    else:
        assessment(Path(sys.argv[1]), Path(sys.argv[2]))
