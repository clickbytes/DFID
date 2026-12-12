"""Recompute C6 interval widths, coverage and RMSE from the archived draws."""
from hashlib import sha256
import json
from math import erf, isfinite, sqrt
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

sim = Path(__file__).resolve().parents[1]
archive = sim / "evidence/epoch-uncertainty-v1"
z = 1.959963984540054


def check(folder):
    expected = {"experiment.json", "summary.json", "cases.json"}
    for line in (folder / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ")
        expected.remove(name)
        assert sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not expected
    cases = json.loads((folder / "cases.json").read_bytes())
    summary = json.loads((folder / "summary.json").read_bytes())
    assert [r["seed"] for r in cases] == list(range(110000, 118192))
    assert [r["years"] for r in summary] == [0, 10, 100, 300, 1000]
    prev = {"complete": 0, "reduced": 0}
    for r in summary:
        t = r["years"]
        assert r["target_year"] == -1000 + t
        reduced = 0.02**2 + (t*0.00005)**2
        complete = reduced + t**4 * 0.000001**2 / 4
        errors = [(b["observed_position"] - 0.4) + t*(b["observed_velocity"] - 0.0004)
                  - t*t*b["acceleration"]/2 for b in cases]
        assert all(map(isfinite, errors))
        assert abs(r["rmse"] - sqrt(sum(e*e for e in errors)/len(errors))) < 1e-12
        for arm, variance in (("reduced", reduced), ("complete", complete)):
            half = z*sqrt(variance)
            expected = erf(half/sqrt(2*complete))
            coverage = sum(abs(e) <= half for e in errors)/len(errors)
            assert abs(r[arm + "_width"] - 2*half) < 1e-12
            assert abs(r["expected_" + arm] - expected) < 1e-10
            assert coverage == r[arm + "_coverage"] and abs(coverage - expected) <= .015
            assert prev[arm] <= r[arm + "_width"]
            prev[arm] = r[arm + "_width"]
        assert r["passed"]
        if t == 0:
            assert r["complete_width"] == r["reduced_width"]
            assert r["complete_coverage"] == r["reduced_coverage"]
    return cases


if __name__ == "__main__":
    frozen = check(archive)
    with TemporaryDirectory() as temp:
        out = Path(temp) / "epoch"
        subprocess.run([sim / "dfid", "experiment", "epoch-uncertainty", "--output", out],
                       check=True, timeout=30)
        fresh = check(out)
        assert all(abs(a[k] - b[k]) < 1e-12 for a, b in zip(frozen, fresh) for k in a)
    print("PASS C6 8192 paired cases, analytic intervals, coverage and replay")
