"""Audit the fixed recommendation on fresh synthetic scene families."""
from hashlib import sha256
from itertools import product
import json
from math import sqrt
from pathlib import Path
from statistics import mean
import subprocess
import sys
from tempfile import TemporaryDirectory

sim = Path(__file__).resolve().parents[1]
archive = sim / "evidence/scene-transfer-v1"
families = ("tilted-sheet", "hollow-shell", "transverse-bands")
seeds = range(130000, 130016)
budgets = (1024, 8192)
designs = tuple(product((16, 32, 64), (1, 4)))
eps = 1e-12


def read(folder):
    files = {"experiment.json", "scores.json"}
    for line in (folder / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ")
        files.remove(name)
        assert sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not files
    meta = json.loads((folder / "experiment.json").read_bytes())
    assert meta["schema"] == "dfid-scene-transfer/1" and tuple(meta["budgets"]) == budgets
    rows = json.loads((folder / "scores.json").read_bytes())
    result = {}
    for entry in rows:
        b, r = entry["budget"], entry["score"]
        n, k, t = r["side"], r["slabs"], r["exposure"]
        assert abs(b - n*n*k*(t + .05)) <= eps and t > 0
        assert r["reference_sd"] == .02
        assert abs(r["reading_sd"] - .02*sqrt(.75/t + .25/t**2)) <= eps
        assert 0 <= r["rmse"] <= 1
        result[b, r["scene"], (n, k), r["seed"]] = r["rmse"]
    assert len(result) == len(rows) == 576
    assert set(result) == set(product(budgets, families, designs, seeds))
    return result


def summarize(rows, table=False):
    passed = []
    for budget, scene in product(budgets, families):
        scores = {d: [rows[budget, scene, d, seed] for seed in seeds] for d in designs}
        means = {d: mean(r) for d, r in scores.items()}
        gains = [a-b for a, b in zip(scores[16, 1], scores[16, 4])]
        positive = sum(g > eps for g in gains)
        passed.append(positive == len(seeds))
        if table:
            cells = [f"{means[d]:.6f}" for d in designs]
            print("| " + " | ".join([str(budget), scene, *cells, f"{mean(gains):+.6f}",
                                      f"{positive}/{len(seeds)}"]) + " |")
    return passed


if __name__ == "__main__":
    frozen = read(archive)
    if "--table" in sys.argv:
        summarize(frozen, table=True)
    else:
        with TemporaryDirectory() as temp:
            out = Path(temp) / "transfer"
            subprocess.run([sim / "dfid", "experiment", "scene-transfer", "--output", out],
                           check=True, timeout=60)
            fresh = read(out)
            assert all(abs(v-frozen[k]) <= eps for k, v in fresh.items())
            assert summarize(fresh) == summarize(frozen)
        decisions = summarize(frozen)
        print(f"PASS C8 576 scores and replay. Consistent gain in {sum(decisions)}/{len(decisions)} cells.")
