#!/usr/bin/env python3
"""Verify the frozen analytical depth-channel design table using the standard library."""
from math import isclose, sqrt
from pathlib import Path
from statistics import NormalDist

DOC = Path(__file__).resolve().parents[1] / "docs/DEPTH-CHANNEL-DESIGN.md"
BUDGETS = (1024, 8192)
SIDES = (16, 32, 64)
MIXING = (0, 0.5, 0.75, 0.9)


def rows():
    normal = NormalDist()
    cutoff = normal.inv_cdf(0.95)
    required_signal = cutoff + normal.inv_cdf(0.8)
    for budget in BUDGETS:
        for side in SIDES:
            exposure = budget / (4 * side**2) - 0.05
            spent = 4 * side**2 * (exposure + 0.05)
            assert exposure > 0 and isclose(spent, budget)
            noise = 0.02 * sqrt(0.75 / exposure + 0.25 / exposure**2)
            contrast_sd = sqrt(2) * noise
            thresholds = []
            for mixing in MIXING:
                threshold = required_signal * contrast_sd / (1 - mixing)
                assert isclose(normal.cdf((1 - mixing) * threshold / contrast_sd - cutoff), 0.8)
                thresholds.append(threshold)
            yield [str(budget), str(side), f"{exposure:.4f}",
                   *(f"{value:.4f}" for value in thresholds)]


def main():
    actual = [line.strip("| ").split(" | ") for line in DOC.read_text().splitlines()
              if any(line.startswith(f"| {budget} | ") for budget in BUDGETS)]
    expected = list(rows())
    if actual != expected:
        raise SystemExit(f"Depth channel table differs from the calculation. Expected {expected}")
    print("PASS six allocations and 24 prespecified Gaussian power calculations")


if __name__ == "__main__":
    main()
