#!/usr/bin/env python3
"""Verify the frozen analytical depth-channel design table using the standard library."""
from math import hypot, isclose, sqrt
from pathlib import Path
from random import Random
import json
import subprocess
import sys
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


def inverse_rows(cli=None):
    normal = NormalDist()
    cutoff = normal.inv_cdf(0.95)
    required_signal = cutoff + normal.inv_cdf(0.8)
    for contrast in (0.25, 0.5):
        for mixing in MIXING:
            target_noise = (1 - mixing) * contrast / (sqrt(2) * required_signal)
            ratio_squared = (0.02 / target_noise)**2
            shot_term = 0.75 * ratio_squared
            exposure = (shot_term + hypot(shot_term, sqrt(ratio_squared))) / 2
            ray_budget = 4 * (exposure + 0.05)
            realized_sd = 0.02 * sqrt(0.75 / exposure + 0.25 / exposure**2)
            if cli:
                measured = subprocess.check_output(
                    [cli, "experiment", "allocation", "0.02", "0.05", "0.25", str(ray_budget)])
                if not isclose(realized_sd, json.loads(measured)["four"]["noise_sd"], rel_tol=1e-12):
                    raise SystemExit("CLI variance disagrees with inverse budget")
            assert isclose(normal.cdf((1 - mixing) * contrast / (sqrt(2) * realized_sd) - cutoff), 0.8)
            yield [str(contrast), str(mixing), *(f"{ray_budget * n**2:.2f}" for n in SIDES)]



def simulate():
    """Apply the four-channel operator to bounded witnesses and simulate readout."""
    normal = NormalDist()
    cutoff = normal.inv_cdf(0.95)

    def mix(profile, mixing):
        mean = sum(profile) / 4
        return tuple((1 - mixing) * value + mixing * mean for value in profile)

    near, far = (1, 1, 0, 0), (0, 0, 1, 1)
    assert mix(near, 0) == near and mix(far, 0) == far
    assert mix(near, 1) == mix(far, 1) == (0.5,) * 4

    rng = Random(541021)
    draws = [(rng.gauss(0, 1), rng.gauss(0, 1)) for _ in range(50000)]
    worst = 0.0
    count_at_target = 0
    for budget in BUDGETS:
        for side in SIDES:
            exposure = budget / (4 * side**2) - 0.05
            noise = 0.02 * sqrt(0.75 / exposure + 0.25 / exposure**2)
            contrast_sd = sqrt(2) * noise
            for mixing in (*MIXING, 1):
                required = ((cutoff + normal.inv_cdf(0.8)) * contrast_sd / (1 - mixing)
                            if mixing < 1 else float("inf"))
                contrast = min(1.0, required)
                count_at_target += required <= 1
                first, second, _, _ = mix((0.5 + contrast/2, 0.5 - contrast/2, 0.5, 0.5), mixing)
                threshold = cutoff * contrast_sd
                hits = sum((first + noise*a) - (second + noise*b) > threshold for a, b in draws)
                expected = normal.cdf((1 - mixing) * contrast / contrast_sd - cutoff)
                error = abs(hits / len(draws) - expected)
                worst = max(worst, error)
                if error > 0.01:
                    raise SystemExit(f"Monte Carlo disagreement at {budget=}, {side=}, {mixing=}: {error}")
    print(f"PASS rank-one witnesses and 30 simulations. {count_at_target} reachable 80% targets. "
          f"Maximum empirical power error = {worst:.5f}")



def main():
    actual = [line.strip("| ").split(" | ") for line in DOC.read_text().splitlines()
              if any(line.startswith(f"| {budget} | ") for budget in BUDGETS)]
    expected = list(rows())
    if actual != expected:
        raise SystemExit(f"Depth channel table differs from the calculation. Expected {expected}")
    print("PASS six allocations and 24 prespecified Gaussian power calculations")
    inverse = [line.strip("| ").split(" | ") for line in DOC.read_text().splitlines()
               if line.startswith(("| 0.25 | ", "| 0.5 | "))]
    cli = sys.argv[sys.argv.index("--cli") + 1] if "--cli" in sys.argv else None
    if inverse != list(inverse_rows(cli)):
        raise SystemExit("Inverse budget table differs from the calculation.")
    print("PASS eight minimum field budget cases" + (" against the allocation CLI" if cli else ""))
    if "--simulate" in sys.argv:
        simulate()


if __name__ == "__main__":
    main()
