"""Audit C7 budget allocation and regenerate the sampled Pareto frontier."""
from hashlib import sha256
from itertools import product
import json
from math import sqrt
from pathlib import Path
from statistics import mean
import subprocess
import sys
from tempfile import TemporaryDirectory
from noise import scenes, sides, slabs, tol

sim = Path(__file__).resolve().parents[1]
archive = sim / "evidence/cost-frontier-v1"
budgets = (1024, 2048, 4096, 8192)
seeds = range(120000, 120016)
designs = tuple(product(budgets, sides, slabs))


def check(folder):
    expected = {"experiment.json", "scores.json"}
    for record in (folder / "SHA256SUMS").read_text().splitlines():
        digest, name = record.split("  ")
        expected.remove(name)
        assert sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not expected
    rows = json.loads((folder / "scores.json").read_bytes())
    indexed = {}
    for row in rows:
        budget, r = row["budget"], row["score"]
        n, k, t = (r[name] for name in ("side", "slabs", "exposure"))
        assert r["reference_sd"] == .02 and t > 0
        assert abs(budget - n*n*k*(t + .05)) <= tol
        assert abs(r["reading_sd"] - .02*sqrt(.75/t + .25/t**2)) <= tol
        assert 0 <= r["rmse"] <= 1
        indexed[budget, n, k, r["scene"], r["seed"]] = r["rmse"]
    assert len(rows) == len(indexed) == 2304
    assert set(indexed) == set(product(budgets, sides, slabs, scenes, seeds))
    return indexed


def summarize(rows):
    clusters = {d: [mean(rows[d + (scene, seed)] for scene in scenes[1:]) for seed in seeds]
                for d in designs}
    means = {d: mean(scores) for d, scores in clusters.items()}
    frontier = [d for d in designs if not any(
        p[0] <= d[0] and means[p] <= means[d] and (p[0] < d[0] or means[p] < means[d])
        for p in designs)]
    for d in designs:
        yield d, means[d], mean(rows[d + ("uniform", seed)] for seed in seeds), d in frontier
    print()
    for budget in budgets:
        candidates = [d for d in designs if d[0] == budget]
        for best in [d for d in candidates if means[d] == min(means[p] for p in candidates)]:
            gains = [a-b for a, b in zip(clusters[budget, 16, 1], clusters[best])]
            print(budget, best[1:], f"gain={mean(gains):.8f}", f"positive={sum(g > tol for g in gains)}/16")
    print()
    for a, b in zip(frontier, frontier[1:]):
        if b[0] > a[0]:
            gain = means[a] - means[b]
            print(a, b, f"extra={b[0]-a[0]}", f"gain={gain:.8f}", f"gain/unit={gain/(b[0]-a[0]):.8g}")


if __name__ == "__main__":
    frozen = check(archive)
    if "--table" in sys.argv:
        for (budget, n, k), rmse, uniform, frontier in summarize(frozen):
            print(f"| {budget} | {n} | {k} | {rmse:.8f} | {uniform:.8f} | {'Yes' if frontier else 'No'} |")
    else:
        with TemporaryDirectory() as temp:
            out = Path(temp) / "cost"
            subprocess.run([sim / "dfid", "experiment", "cost-frontier", "--output", out],
                           check=True, timeout=90)
            assert all(abs(v-frozen[k]) <= tol for k, v in check(out).items())
        print("PASS C7 2304 scores, fixed budget, reading variance and replay")
