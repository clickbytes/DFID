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


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    select(Path(sys.argv[1]))
