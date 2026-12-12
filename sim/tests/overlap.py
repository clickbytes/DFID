"""Audit C4 coverage using the variance of a difference of correlated means."""
import gzip
from hashlib import sha256
import json
from math import erf, isfinite, sqrt
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

sim = Path(__file__).resolve().parents[1]
archive = sim / "evidence/overlap-v1"
overlaps = range(0, 65, 16)
seeds = range(90000, 98192)
z = 1.959963984540054


def check(folder, compressed):
    filename = "observations.json.gz" if compressed else "observations.json"
    files = {"experiment.json", "summary.json", filename}
    for line in (folder / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ")
        files.remove(name)
        assert sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not files
    raw = (folder / filename).read_bytes()
    rows = json.loads(gzip.decompress(raw) if compressed else raw)
    meta = json.loads((folder / "experiment.json").read_bytes())
    assert meta["schema"] == "dfid-overlap/1"
    assert (meta["readings"], meta["calibration_sd"], meta["read_sd"], meta["truth"]) == (64, .08, .04, .125)
    pairs = {(r["seed"], r["overlap"]): (r["first"], r["second"]) for r in rows}
    assert len(rows) == len(pairs) == len(seeds) * len(overlaps)
    summary = json.loads((folder / "summary.json").read_bytes())
    assert [r["overlap"] for r in summary] == list(overlaps)
    previous = float("inf")
    for result in summary:
        m = result["overlap"]
        marginal = 2 * (.08**2 + .04**2) / 64
        covariance = m * .08**2 / 64**2
        aware = marginal - 2*covariance
        for label, variance in (("independent", marginal), ("aware", aware)):
            half = z * sqrt(variance)
            errors = [abs(b - a - .125) for a, b in (pairs[s, m] for s in seeds)]
            assert all(map(isfinite, errors))
            coverage = sum(e <= half for e in errors) / len(errors)
            expected = erf(half / sqrt(2*aware))
            assert abs(result[label + "_width"] - 2*half) < 1e-12
            assert abs(result["expected_" + label] - expected) < 1e-10
            assert result[label + "_coverage"] == coverage
            assert abs(coverage - expected) <= .015
        assert result["count"] == len(seeds) and result["passed"]
        assert result["aware_width"] < previous
        previous = result["aware_width"]
        if m == 0:
            assert result["aware_width"] == result["independent_width"]
            assert result["aware_coverage"] == result["independent_coverage"]
    return pairs


if __name__ == "__main__":
    frozen = check(archive, True)
    with TemporaryDirectory() as temp:
        out = Path(temp) / "overlap"
        subprocess.run([sim / "dfid", "experiment", "overlap", "--output", out],
                       check=True, timeout=30)
        fresh = check(out, False)
        assert all(abs(a-b) < 1e-12 for key in frozen for a, b in zip(frozen[key], fresh[key]))
    print("PASS C4 40960 patch pairs, analytic variance, coverage and replay")
