"""B9 offline audit from frozen cell scores or a development harness on stdin.

Rebuild exposure costs, all paired gains, family-wise bootstrap and selections.
The cell-level voxel scores are inputs. This audit does not rerun inference.
"""
from hashlib import sha256
from itertools import product
import json
import math
from pathlib import Path
from statistics import quantiles
import sys

from volume_coverage import bootstrap_indices
from volume_matrix import SCENES

DIGEST = "07d0a9d6290fdbf4a8977260d174155c4806b876384540aa60e038682464864e"
GRID = [1, 1.25, 1.5, 87/55, 2, 2.5, 3, 3.5, 4]
ESTIMATORS = ("uniform", "sparse")


def require(ok, detail):
    if not ok:
        raise ValueError(f"B9 audit failed: {detail}")


def close(x, y, field):
    require(math.isclose(x, y, rel_tol=0, abs_tol=1e-13), (field, x, y))


def average(values):
    return math.fsum(values) / len(values)


def costs(allocations):
    expected = [(1, 1)] + [(4, b) for b in GRID]
    require([(r["slabs"], r["budget_per_ray"]) for r in allocations] == expected, "allocation grid")
    sd = {}
    for (k, b), row in zip(expected, allocations):
        t = b/k - .05
        shot = .05**2 * .75/t
        read = .05**2 * .25/t**2
        sigma = sd[k, b] = math.sqrt(shot + read)
        for key, value in (("setup_total", k*.05), ("exposure_per_reading", t),
                           ("shot_variance", shot), ("read_variance", read),
                           ("noise_sd", sigma), ("column_equivalent_sd", sigma/math.sqrt(k))):
            close(row[key], value, key)
    close(sd[4, 87/55] / 2, sd[1, 1], "column precision anchor")
    close(sd[4, 4], sd[1, 1], "reading precision anchor")
    return sd


def review(p, allocations, rows, result):
    seeds = range(p["first_seed"], p["first_seed"] + p["count"])
    sd = costs(allocations)
    index = {(r["seed"], r["scene"], (r["slabs"], r["budget"])): r for r in rows}
    require(len(index) == len(rows) and set(index) == set(product(seeds, SCENES, sd)), "paired matrix")
    for (_, _, arm), r in index.items():
        close(r["sd"], sd[arm], "reading SD")
        require(all(0 <= r[f] <= 1 for f in ("weight", "uniform_rmse", "sparse_rmse")), "fit and scores")
        h = r["observation_sha256"]
        require(len(h) == 64 and set(h) <= set("0123456789abcdef"), "observation digest")

    contrasts, means = {}, {}
    for name in ESTIMATORS:
        points = result[name]["points"]
        require([point["budget"] for point in points] == GRID, "reported grid")
        field = name + "_rmse"
        for b, point in zip(GRID, points):
            require(set(point["by_scene"]) == set(SCENES), "reported scenes")
            gains = {}
            for scene in SCENES:
                gains[scene] = [index[s, scene, (1, 1)][field] - index[s, scene, (4, b)][field] for s in seeds]
                close(point["by_scene"][scene], average(gains[scene]), scene)
            clusters = [average([g[i] for scene, g in gains.items() if scene != "uniform"])
                        for i in range(len(seeds))]
            mean = means[name, b] = average(clusters)
            close(point["gain"], mean, "gain")
            # Center before resampling, preserving the same joint contrasts.
            contrasts[name, b] = [x - mean for x in clusters]

    maxima = []
    for draw in bootstrap_indices(p["bootstrap_seed"], len(seeds), p["resamples"]):
        maxima.append(max(math.fsum(vector[i] for i in draw) for vector in contrasts.values()) / len(seeds))
    critical = max(0, quantiles(maxima, n=100, method="inclusive")[94])
    close(result["critical_value"], critical, "joint critical value")
    for name in ESTIMATORS:
        qualifying = []
        for point in result[name]["points"]:
            lower = means[name, point["budget"]] - critical
            close(point["lower95"], lower, "simultaneous lower bound")
            if lower > 0:
                qualifying.append(point["budget"])
        require(result[name]["qualifying"] == qualifying, "all qualifying budgets")
        first = qualifying[0] if qualifying else None
        require(result[name]["first_qualifying"] == first, "first qualifying budget")


def audit(path):
    raw = (Path(__file__).resolve().parents[1] / "protocols/budget-curve-v1.json").read_bytes()
    require(sha256(raw).hexdigest() == DIGEST, "protocol digest")
    p = json.loads(raw)
    if path == "--development":
        data = json.load(sys.stdin)
        p.update(first_seed=700, count=4, bootstrap_seed=704, resamples=100)
        require(data["protocol"] == p, "development controls")
        allocations, rows, result = data["allocations"], data["rows"], data["result"]
    else:
        folder = Path(path)
        required = {"REPORT.md", "scores.json", "experiment.json", "validation.json"}
        for line in (folder / "SHA256SUMS").read_text().splitlines():
            digest, name = line.split("  ", 1)
            require(name in required, "expected unique artifact")
            required.remove(name)
            require(sha256((folder / name).read_bytes()).hexdigest() == digest, name)
        require(not required, "complete archive")
        meta = json.loads((folder / "experiment.json").read_bytes())
        require(meta["protocol"] == p and meta["protocol_sha256"] == DIGEST, "protocol")
        require(meta["provenance"]["synthetic"] is True and meta["provenance"]["hardware_ranking"] is None,
                "synthetic provenance")
        allocations = meta["allocations"]
        rows = json.loads((folder / "scores.json").read_bytes())
        result = json.loads((folder / "validation.json").read_bytes())
    review(p, allocations, rows[::-1], result)
    print(f"PASS B9 resource grid, paired gains and simultaneous bootstrap decisions for {len(rows)} rows")


if __name__ == "__main__":
    audit(sys.argv[1])
