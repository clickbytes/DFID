"""B5 independent dense parity on development seed 703, optional read-only archive audit.

The optional pilot review checks its recorded decisions, digests and identities.
It does not regenerate the large scenes or claim to recover arrays from a digest.
"""
from hashlib import sha256
import json
from math import fsum, isclose, isfinite, sqrt
import os
from pathlib import Path
import re
from statistics import NormalDist
from struct import pack
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
cli = Path(os.environ.get("DFID_TEST_CLI", root / "dfid")).resolve()
protocol = root / "protocols/planes-v1.json"
frozen = "47464803f9f791a57e5626ed3e68e830affc3c90acff90b2f83bfa1d16c6bd7c"
arms = (("column", "column", "columns", 1, .05), ("four", "slabs", "slabs", 4, .10))


def invoke(cwd, *args, error=False):
    p = subprocess.run([cli, "experiment", *map(str, args)], cwd=cwd,
                       text=True, capture_output=True, timeout=30)
    assert p.returncode == (2 if error else 0), (args, p.returncode, p.stderr)
    if error:
        assert not p.stdout and p.stderr
        return
    return json.loads(p.stdout)


def close(x, y):
    assert isclose(x, y, abs_tol=1e-12, rel_tol=1e-10), (x, y)


def digest(values):
    return sha256(pack(f"<{len(values)}d", *values)).hexdigest()


def read(folder, name):
    return json.loads((folder / f"{name}.json").read_bytes())


def check_archive(folder, config):
    names = {"experiment.json", "performance.json", "scores.json", "validation.json", "REPORT.md"}
    for line in (folder / "SHA256SUMS").read_text().splitlines():
        checksum, name = line.split("  ", 1)
        assert name in names and checksum == sha256((folder / name).read_bytes()).hexdigest()
        names.remove(name)
    assert not names
    plan = json.loads(config.read_bytes())
    n = plan["side"]
    exp = read(folder, "experiment")
    assert exp["protocol"] == plan and exp["protocol_sha256"] == sha256(config.read_bytes()).hexdigest()
    assert exp["provenance"]["synthetic"] is True and exp["provenance"]["hardware_ranking"] is None
    scenes = set(plan["scenes"])
    scores = read(folder, "scores")
    assert len(scores) == len(scenes) == 6 and {x["scene"] for x in scores} == scenes
    digests = set()
    for arm, _, _, k, sd in arms:
        allocation = exp[arm]
        assert allocation["slabs"] == k and allocation["budget_per_ray"] == 1
        close(allocation["exposure_per_reading"], 1/k)
        close(allocation["noise_sd"], sd)
        close(allocation["column_equivalent_sd"], .05)
        # One noise stream per geometry and seed across scenes. Clipping a confidence
        # set to [0,1] cannot remove a hit on any valid density mean.
        assert len({r[arm]["result"]["confidence_hits"] for r in scores}) == 1
    identities = True
    for row in scores:
        assert row["density_sha256"] == row["replay_sha256"]
        digests.add(row["density_sha256"])
        for arm, _, _, k, _ in arms:
            detail = row[arm]
            digests.add(detail["observation_sha256"])
            assert 0 <= detail["weight"] <= 1
            assert detail["iterations"] == (0 if detail["weight"] in (0, 1) else 48)
            score = detail["result"]
            count = n*n*k
            assert score["slabs"] == k and score["count"] == count
            assert 0 <= score["empty_confidence_sets"] <= count - score["confidence_hits"] <= count
            oracle = score["oracle_mse"]
            assert 0 <= oracle <= .25 + 1e-12
            close(score["oracle_rmse"], sqrt(oracle))
            if row["scene"] == "uniform":
                close(oracle, 0)
            for method in ("baseline", "sparse"):
                model = score[method]
                assert 0 <= model["posterior_hits"] <= count
                assert 0 <= model["voxel_mse"] <= 1 and 0 <= model["mean_mse"] <= 1
                close(model["voxel_rmse"], sqrt(model["voxel_mse"]))
                error = abs(model["voxel_mse"] - oracle - model["mean_mse"])
                close(model["identity_error"], error)
                identities &= error <= 1e-10
            if detail["weight"] == 0:
                assert score["baseline"] == score["sparse"]
        identities &= row["four"]["result"]["oracle_mse"] <= row["column"]["result"]["oracle_mse"] + 1e-10
    assert len(digests) == 18 and all(re.fullmatch("[0-9a-f]{64}", h) and int(h, 16) for h in digests)
    perf = read(folder, "performance")
    assert perf["dense_bytes"] == 8*n**3 and perf["peak_bytes"] > 0
    assert len(perf["scenes"]) == len(scenes) and {r["scene"] for r in perf["scenes"]} == scenes
    for r in perf["scenes"]:
        assert r["projection_bytes"] > 0
        assert all(isfinite(r[t]) and r[t] >= 0 for t in ("projection_ms", "inference_ms", "validation_ms"))
    budget = all(4*r["projection_bytes"] < perf["dense_bytes"] for r in perf["scenes"]) if n == 256 else None
    decision = read(folder, "validation")
    assert decision["identities_passed"] is identities
    assert decision["allocation_passed"] is budget and decision["passed"] is (identities and budget is not False)
    assert decision["passed"], "B5 accounting or allocation screen failed"
    return scores


def score_dense(row, arm, channel, key, k, sd):
    with tempfile.TemporaryDirectory() as work:
        folder = Path(work)
        invoke(folder, "run", "--universe", row["scene"], "--grid", 16, "--seed", 703,
               "--noise", sd, "--output", "dense")
        density = read(folder / "dense", "ground-truth")["density"]
        readings = read(folder / "dense", "observations")
    assert digest(density) == row["density_sha256"]
    observed = readings[key]
    assert digest(observed) == row[arm]["observation_sha256"]

    # Reconstruct the selected channel in a new directory without truth or other geometry.
    hidden = "slabs" if k == 1 else "columns"
    readings[hidden] = [None] * len(readings[hidden])
    with tempfile.TemporaryDirectory() as work:
        blind = Path(work)
        (blind / "x.json").write_text(json.dumps(readings))
        estimates = {"baseline": invoke(blind, "infer", "x.json"), "sparse": invoke(blind, "sparse", "x.json")}
        assert list(blind.iterdir()) == [blind / "x.json"]
    close(estimates["sparse"][channel]["weight"], row[arm]["weight"])
    assert estimates["sparse"][channel]["iterations"] == row[arm]["iterations"]

    area = 16**2
    depth = 16//k
    count = area*k
    assert len(density) == 16**3 and len(observed) == count
    groups = [density[z*area+i:(z+depth)*area+i:area] for z in range(0, 16, depth) for i in range(area)]
    targets = [fsum(group)/depth for group in groups]
    expected = row[arm]["result"]
    radius = NormalDist().inv_cdf(.975)*sd
    hits = sum(abs(y-t) <= radius for y, t in zip(observed, targets))
    empty = sum(y < -radius or y > 1+radius for y in observed)
    assert expected["confidence_hits"] == hits and expected["empty_confidence_sets"] == empty

    def voxel_mse(means):
        return fsum((x-m)**2 for group, m in zip(groups, means) for x in group)/len(density)

    close(expected["oracle_mse"], voxel_mse(targets))
    for label, estimate in estimates.items():
        means = estimate["reconstruction"][channel]["mean"]
        intervals = estimate["uncertainty"][channel]
        lower, upper = intervals["lower95"], intervals["upper95"]
        assert len(means) == len(lower) == len(upper) == count
        close(expected[label]["voxel_mse"], voxel_mse(means))
        close(expected[label]["mean_mse"], fsum((m-t)**2 for m, t in zip(means, targets))/count)
        assert expected[label]["posterior_hits"] == sum(l <= t <= u for l, t, u in zip(lower, targets, upper))


def controls():
    with tempfile.TemporaryDirectory() as work:
        cwd = Path(work)
        out = cwd / "study"
        config = cwd / "dev.json"
        plan = dict(json.loads(protocol.read_bytes()), seed=703, side=16)
        config.write_text(json.dumps(plan))
        invoke(cwd, "planes", config, out)
        for row in check_archive(out, config):
            for args in arms:
                score_dense(row, *args)
        seal = (out / "SHA256SUMS").read_bytes()
        invoke(cwd, "planes", config, out, error=True)
        assert (out / "SHA256SUMS").read_bytes() == seal
        check_archive(out, config)
        for patch in [dict(side=8), dict(schema="invalid"), dict(distance_ly=.5),
                      dict(budget_per_ray=0), dict(read_variance_fraction=1.1),
                      dict(scenes=["uniform"]*6), dict(unexpected=True)]:
            config.write_text(json.dumps(plan | patch))
            invoke(cwd, "planes", config, "invalid", error=True)
            assert not (cwd / "invalid").exists()


if __name__ == "__main__":
    if len(sys.argv) > 2:
        raise SystemExit("Usage: python3 -B tests/plane_cli.py [EVIDENCE_FOLDER]")
    assert sha256(protocol.read_bytes()).hexdigest() == frozen
    controls()
    print("PASS B5 dense and streamed hashes, blinded estimates, independent MSE and interval checks, invalid inputs")
    if len(sys.argv) == 2:
        check_archive(Path(sys.argv[1]), protocol)
        print("PASS B5 archived arithmetic, measurement support, allocation gate and checksums")
