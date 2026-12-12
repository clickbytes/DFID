"""Audit C5 pairing, recompute coverage decisions and optionally emit the table."""
from hashlib import sha256
from itertools import product
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

sim = Path(__file__).resolve().parents[1]
archive = sim / "evidence/stratified-coverage-v1"
scenes = ("uniform", "gaussian-cloud", "filaments", "overlapping-clouds",
          "moving-cloud", "multi-component")
levels = (.025, .05, .1)
seeds = range(100000, 100032)
strata = ("below_point_zero_one", "remaining")


def check(folder):
    expected = {"experiment.json", "scores.json"}
    for line in (folder / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ")
        expected.remove(name)
        assert sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not expected
    rows = json.loads((folder / "scores.json").read_bytes())
    indexed = {(r["scene"], r["seed"], r["sd"], r["condition"]): r for r in rows}
    assert len(rows) == len(indexed) == 1152
    for scene, seed, sd in product(scenes, seeds, levels):
        u, s = (indexed[scene, seed, sd, method] for method in ("uniform", "sparse"))
        for r in (u, s):
            assert r["slabs"] == 4 and 0 <= r["voxel_rmse"] <= 1
            assert sum(r[name]["total"] for name in strata) == 1024
        for name in strata:
            for field in ("total", "confidence_hits", "empty"):
                assert u[name][field] == s[name][field]
            for b in (u[name], s[name]):
                n = b["total"]
                assert 0 <= b["posterior_hits"] <= n
                assert 0 <= b["confidence_hits"] <= n - b["empty"] <= n
    return indexed


def summarize(rows):
    for scene, sd, stratum in product(scenes, levels, strata):
        u, s = ([rows[scene, seed, sd, method][stratum] for seed in seeds]
                for method in ("uniform", "sparse"))
        n = sum(b["total"] for b in u)
        clusters = sum(b["total"] > 0 for b in u)
        hits = [sum(b[key] for b in method) for method, key in
                ((u, "posterior_hits"), (s, "posterior_hits"), (u, "confidence_hits"))]
        supported = n >= 1024 and clusters >= 8
        yield scene, sd, stratum, n, clusters, hits, supported


if __name__ == "__main__":
    frozen = check(archive)
    if "--table" in sys.argv:
        for scene, sd, stratum, n, clusters, hits, supported in summarize(frozen):
            coverage = [f"{h/n:.2%}" + (" (fail)" if supported and not .9 <= h/n <= .99 else "")
                        if n else "—" for h in hits]
            print("| " + " | ".join(map(str, (scene, sd, "< 0.01" if stratum == strata[0] else "≥ 0.01",
                                             n, clusters, *coverage, "Yes" if supported else "No"))) + " |")
    else:
        with TemporaryDirectory() as temp:
            out = Path(temp) / "coverage"
            subprocess.run([sim / "dfid", "experiment", "stratified-coverage", "--output", out],
                           check=True, timeout=60)
            fresh = check(out)
            assert all(frozen[k][name] == fresh[k][name] for k in frozen for name in strata)
            assert list(summarize(frozen)) == list(summarize(fresh))
        print("PASS C5 1152 paired rows, all supported strata and archived replay")
