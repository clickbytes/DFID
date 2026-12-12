"""Audit the fixed field budget, complete pairing and archived C3 replay."""
from itertools import product
import json
from hashlib import sha256
from math import isclose, sqrt
from pathlib import Path
from statistics import mean
import subprocess
from tempfile import TemporaryDirectory

sim = Path(__file__).resolve().parents[1]
archive = sim / "evidence/noise-v1"
scenes = ("uniform", "gaussian-cloud", "filaments", "overlapping-clouds",
          "moving-cloud", "multi-component")
seeds = range(82000, 82032)
sides = (16, 32, 64)
slabs = (1, 4)
levels = (0, .005, .02, .05)
tol = 1e-12


def check(folder):
    expected = {"experiment.json", "scores.json", "summary.json"}
    for line in (folder / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ")
        expected.remove(name)
        assert sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not expected
    data = json.loads((folder / "scores.json").read_bytes())
    rows = {}
    for r in data:
        key = tuple(r[k] for k in ("scene", "seed", "side", "slabs", "reference_sd"))
        _, _, n, k, sd = key
        t = r["exposure"]
        assert t > 0 and isclose(n*n*k*(t + .05), 1024, abs_tol=tol, rel_tol=0)
        assert abs(r["reading_sd"] - sd*sqrt(.75/t + .25/t**2)) <= tol
        assert 0 <= r["rmse"] <= 1
        rows[key] = r["rmse"]
    assert len(data) == 4608 and set(rows) == set(product(scenes, seeds, sides, slabs, levels))
    for scene, seed, k in product(scenes, seeds, slabs):
        a, b, c = (rows[scene, seed, n, k, 0] for n in sides)
        assert b <= a + tol and c <= b + tol
        if scene == "uniform":
            assert max(a, b, c) <= tol
    summary = json.loads((folder / "summary.json").read_bytes())
    groups = {(g["scene"], g["side"], g["slabs"], g["reference_sd"]): g["mean_rmse"]
              for g in summary["groups"]}
    assert len(summary["groups"]) == len(groups) == 144
    for (scene, n, k, sd), value in groups.items():
        assert abs(value - mean(rows[scene, s, n, k, sd] for s in seeds)) <= tol
    contrasts = {(c["slabs"], c["reference_sd"]): c for c in summary["contrasts"]}
    assert len(summary["contrasts"]) == len(contrasts) == 8
    for k, sd in product(slabs, levels):
        c = contrasts[k, sd]
        gains = [mean(rows[s, seed, 16, k, sd] - rows[s, seed, 64, k, sd]
                      for s in scenes[1:]) for seed in seeds]
        assert abs(c["mean_gain"] - mean(gains)) <= tol
        assert abs(c["min_gain"] - min(gains)) <= tol
        assert c["positive_clusters"] == sum(x > tol for x in gains)
        assert c["consistent"] == all(x > tol for x in gains)
    return rows


if __name__ == "__main__":
    frozen = check(archive)
    with TemporaryDirectory() as temp:
        out = Path(temp) / "noise"
        subprocess.run([sim / "dfid", "experiment", "noise", "--output", out],
                       check=True, timeout=180)
        assert all(abs(v - frozen[k]) <= tol for k, v in check(out).items())
    print("PASS C3 4608 scores, fixed field budget, paired contrasts and replay")
