"""B6 independent audit. Read an archive or pipe the six development seed results on stdin.

Reconstruct the exact noise terms and shared draw from the protocol. This does not execute
the scene generator, prior fits or any study. Posterior estimates and signal levels are
saved inputs to this audit. Their aggregate errors can be checked without rerunning them.
"""
from functools import cache
from hashlib import sha256
from itertools import product
import json
import math
from pathlib import Path
from statistics import NormalDist, quantiles
import sys

from volume_coverage import bootstrap_indices
from volume_matrix import SCENES

DIGEST = "983cb4dada81d566c94af904f3dcf648bde67643b71f8f754fc54054165b193c"
NORMAL = NormalDist()
Z = NORMAL.inv_cdf(.975)
OFFSET = .005


def require(condition, detail):
    if not condition:
        raise ValueError(f"B6 audit failed: {detail}")


def close(x, y, detail):
    require(math.isclose(x, y, rel_tol=1e-11, abs_tol=1e-12), (detail, x, y))


def average(values):
    values = tuple(values)
    return math.fsum(values) / len(values)


@cache
def gaussian_mean(stream, seed, count):
    key = f"dfid-volume/1/{stream}/{seed}".encode("utf-8")
    state = int.from_bytes(sha256(key).digest()[:8], "little")
    mask = (1 << 64) - 1

    def unit():
        nonlocal state
        state = (state + 0x9E3779B97F4A7C15) & mask
        x = ((state ^ (state >> 30)) * 0xBF58476D1CE4E5B9) & mask
        x = ((x ^ (x >> 27)) * 0x94D049BB133111EB) & mask
        return ((x ^ (x >> 31)) >> 11) / 2**53

    return average(math.sqrt(-2 * math.log1p(-unit())) * math.cos(math.tau * unit())
                   for _ in range(count))


def check_arm(k, tau, rows, summary):
    count = 16**2 * k
    sigma = .05 * math.sqrt(k)
    # Derive variance by summing diagonal and off-diagonal entries separately.
    diagonal = (sigma**2 + tau**2) / count
    cross = (count - 1) * tau**2 / count
    true_se = math.sqrt(diagonal + cross)
    require(summary["count"] == len(rows), "summary count")
    hits = {}
    for mode, se in (("naive", math.sqrt(diagonal)), ("aware", true_se)):
        expected = 2 * NORMAL.cdf(Z * se / true_se) - 1
        close(summary["expected_" + mode], expected, "expected coverage")
        events = []
        for r in rows:
            require(r["independent_sd"] == sigma, "independent SD")
            seed = r["seed"]
            estimated = r["estimate"]
            residual = sigma * gaussian_mean(f"noise/16/{k}", seed, count)
            if tau:
                residual += tau * gaussian_mean("global-calibration/v1", seed, 1)
            close(estimated["mean"] - r["truth"], residual, "linear residual")
            low, high = estimated["mean"] - Z * se, estimated["mean"] + Z * se
            for key, value in [("standard_error", se), ("lower95", low), ("upper95", high),
                               ("expected_coverage", expected)]:
                close(estimated[mode][key], value, key)
            if not tau:
                require(estimated["naive"] == estimated["aware"], "zero-offset interval equality")
            hit = abs(residual) <= Z * se
            require(r[mode + "_hit"] is hit, "independent coverage event")
            events.append(hit)
        require(summary[mode + "_hits"] == sum(events), "hits")
        close(summary[mode + "_coverage"], average(events), "coverage")
        hits[mode] = events
    for name, key in [("direct", "mean"), ("uniform", "uniform_mean"), ("sparse", "sparse_mean")]:
        errors = [r["estimate"][key] - r["truth"] for r in rows]
        close(summary[name]["bias"], average(errors), "bias")
        close(summary[name]["rmse"], math.sqrt(average(e*e for e in errors)), "RMSE")
    return [a - n for a, n in zip(hits["aware"], hits["naive"])]


def review(protocol, rows, decision):
    seeds = range(protocol["first_seed"], protocol["first_seed"] + protocol["count"])
    index = {(r["seed"], r["slabs"], r["offset_sd"]): r for r in rows}
    keys = set(product(seeds, (1, 4), (0, OFFSET)))
    require(len(rows) == len(index) and set(index) == keys, "complete unique paired cells")
    for (seed, k, tau), r in index.items():
        require(r["scene"] == SCENES[(seed - seeds.start) % len(SCENES)], "balanced scene order")
        require(0 <= r["truth"] <= 1 and r["truth"] == index[seed, 1, 0]["truth"], "paired truth")
        require(0 <= r["estimate"]["uniform_mean"] <= 1 and
                0 <= r["estimate"]["sparse_mean"] <= 1, "bounded posterior estimates")
        digest = r["observation_sha256"]
        require(len(digest) == 64 and set(digest) <= set("0123456789abcdef"), "measurement digest")
    screens = {1: decision["column"], 4: decision["four"]}
    gains = {}
    for k, screen in screens.items():
        require(screen["slabs"] == k, "geometry")
        for tau, label in [(0, "control"), (OFFSET, "challenge")]:
            cells = [index[s, k, tau] for s in seeds]
            deltas = check_arm(k, tau, cells, screen[label])
            if tau:
                gains[k] = deltas
            else:
                require(not any(deltas), "zero-offset hit equality")

    # Use one draw per whole seed, shared across both geometries.
    samples = {1: [], 4: []}
    for draw in bootstrap_indices(protocol["bootstrap_seed"], len(seeds), protocol["resamples"]):
        for k in gains:
            samples[k].append(sum(gains[k][i] for i in draw) / len(draw))
    passed = []
    for k, screen in screens.items():
        q = quantiles(samples[k], n=1000, method="inclusive")
        for field, value in [("mean", average(gains[k])), ("lower95", q[24]), ("upper95", q[974])]:
            close(screen["coverage_gain"][field], value, field)
        arm = screen["challenge"]
        checks = dict(control_passed=.92 <= screen["control"]["aware_coverage"] <= .98,
                      aware_passed=.92 <= arm["aware_coverage"] <= .98,
                      naive_passed=abs(arm["naive_coverage"] - arm["expected_naive"]) <= .07,
                      gain_passed=q[24] > .1)
        require(all(screen[name] is ok for name, ok in checks.items()), "individual thresholds")
        passed.append(all(checks.values()))
        require(screen["passed"] is passed[-1], "geometry decision")
    require(decision["passed"] is all(passed), "joint screen")


def audit(path):
    raw = (Path(__file__).resolve().parents[1] / "protocols/global-calibration-v1.json").read_bytes()
    require(sha256(raw).hexdigest() == DIGEST, "protocol digest")
    p = json.loads(raw)
    if path == "--development":
        data = json.load(sys.stdin)
        p.update(first_seed=700, count=6, bootstrap_seed=704, resamples=100)
        require(data["protocol"] == p, "development controls")
        rows, result = data["rows"], data["result"]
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
        require(meta["protocol"] == p and meta["protocol_sha256"] == DIGEST, "settings")
        require(meta["provenance"]["synthetic"] is True and meta["provenance"]["hardware_ranking"] is None,
                "synthetic provenance")
        rows = json.loads((folder / "scores.json").read_bytes())
        result = json.loads((folder / "validation.json").read_bytes())
    review(p, rows[::-1], result)
    print(f"PASS B6 Gaussian residuals, confidence intervals, paired bootstrap and decisions "
          f"for {len(rows)} rows. Joint screen passed = {result['passed']}")


if __name__ == "__main__":
    audit(sys.argv[1])
