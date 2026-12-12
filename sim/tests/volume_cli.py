"""Black-box volume experiments and an independent projection and scoring oracle."""
import hashlib
import json
import math
import os
from pathlib import Path
from statistics import NormalDist
import subprocess
import tempfile

cli = Path(os.environ.get("DFID_TEST_CLI", Path(__file__).resolve().parents[1] / "dfid")).resolve()
scenes = ("uniform", "gaussian-cloud", "filaments", "overlapping-clouds", "moving-cloud", "multi-component")


def invoke(folder, *args, code=0):
    p = subprocess.run([cli, "experiment", *map(str, args)], cwd=folder, text=True,
                       capture_output=True, timeout=30)
    assert p.returncode == code, (args, p.returncode, p.stderr)
    if code:
        assert not p.stdout and p.stderr
        return
    return json.loads(p.stdout)


def read(folder, name):
    return json.loads((folder / f"{name}.json").read_bytes())


def close(actual, expected):
    assert math.isclose(actual, expected, abs_tol=1e-12, rel_tol=1e-11), (actual, expected)


def check_seal(folder):
    expected = {(p.relative_to(folder).as_posix(), hashlib.sha256(p.read_bytes()).hexdigest())
                for p in folder.rglob("*") if p.is_file() and p != folder / "SHA256SUMS"}
    recorded = (folder / "SHA256SUMS").read_text().splitlines()
    assert len(recorded) == len(expected)
    assert {(path, h) for h, path in (line.split("  ", 1) for line in recorded)} == expected


def check_scores(truth, observations, estimate, intervals, score, slabs, noise):
    n = truth["side"]
    area = n*n
    depth = n // slabs
    count = area * slabs
    means = estimate["mean"]
    assert estimate["thickness"] == depth
    shares = estimate["normalized_slab_intensity"]
    assert len(observations) == len(means) == len(shares) == count
    for ray in range(area):
        values = means[ray::area]
        rank = sum(x is not None for x in observations[ray::area])
        assert intervals["rank_per_ray"][ray] == rank
        assert intervals["nullity_per_ray"][ray] == depth * slabs - rank
        weights = shares[ray::area]
        if slabs == 1 or None in values or sum(values) == 0:
            assert weights == [None] * slabs
        else:
            close(sum(weights), 1)
            for value, weight in zip(values, weights):
                close(weight, value / sum(values))
    measured = covered = unresolved = 0
    squared = absolute = group_squared = residual = widths = 0.0
    for i, reading in enumerate(observations):
        m = means[i]
        lo, hi, left, right, status = (intervals[key][i] for key in
            ("lower95", "upper95", "voxel_envelope_low", "voxel_envelope_high", "status"))
        confidence = intervals["confidence_sets"][i]
        if reading is None:
            assert confidence == {"status": "MISSING", "lower": None, "upper": None}
            assert status == "MISSING" and (m, lo, hi, left, right) == (None,) * 5
            continue
        l = max(0, reading-1.959963984540054*noise)
        h = min(1, reading+1.959963984540054*noise)
        if l > h:
            assert confidence == {"status": "EMPTY", "lower": None, "upper": None}
        else:
            assert confidence["status"] == ("EXACT" if noise == 0 else "INTERVAL")
            close(l, confidence["lower"])
            close(h, confidence["upper"])
        assert 0 <= lo <= hi <= 1 and 0 <= m <= 1
        close(left, max(0, 1-depth*(1-lo)))
        close(right, min(1, depth*hi))
        # One slab shares its estimated density across the entire depth interval.
        slab, ray = divmod(i, area)
        origin = slab * depth * area + ray
        total = 0.0
        for density in truth["density"][origin:origin+area*depth:area]:
            total += density
            squared += (density - m)**2
            absolute += abs(density - m)
        target = total / depth
        if noise == 0:
            assert status == ("EXACT" if reading in (0, 1) else "EXACT_DEPTH_UNRESOLVED")
            assert lo == hi == m == reading == target
        else:
            assert status == "INFERRED_DEPTH_UNRESOLVED"
            if 0 <= reading <= 1:
                # A normal likelihood on [0,1] with a uniform prior has a truncated normal posterior.
                normal = NormalDist(reading, noise)
                start = normal.cdf(0)
                mass = normal.cdf(1) - start
                close(m, reading + noise**2 * (normal.pdf(0) - normal.pdf(1)) / mass)
                close(lo, normal.inv_cdf(start + 0.025 * mass))
                close(hi, normal.inv_cdf(start + 0.975 * mass))
        group_squared += (m-target)**2
        residual = max(residual, abs(m-reading))
        widths += hi-lo
        measured += 1
        covered += lo <= target <= hi
        unresolved += status.endswith("_DEPTH_UNRESOLVED")
    assert score["measured"] == measured and score["total"] == count and score["unresolved"] == unresolved
    close(score["supported_fraction"], measured/count)
    if measured:
        close(score["voxel_rmse"], math.sqrt(squared / (measured*depth)))
        close(score["voxel_mae"], absolute / (measured*depth))
        close(score["slab_rmse"], math.sqrt(group_squared / measured))
        close(score["slab_coverage95"], covered/measured)
        close(score["max_reprojection_error"], residual)
        close(score["mean_interval_width"], widths/measured)
    else:
        assert all(score[key] is None for key in ("voxel_rmse", "voxel_mae", "slab_rmse",
                   "slab_coverage95", "max_reprojection_error", "mean_interval_width"))
    pair = estimate["example"]
    if pair:
        assert pair["near"] == pair["far"][::-1] and pair["near"] != pair["far"]
        assert len(pair["near"]) == depth and all(0 <= v <= 1 for v in pair["near"])
        close(sum(pair["near"])/depth, means[pair["index"]])
    else:
        assert all(m in (None, 0, 1) for m in means)


def check_trial(folder, side, noise):
    truth = read(folder, "ground-truth")
    obs = read(folder, "observations")
    assert truth["side"] == side and len(truth["density"]) == side**3
    assert truth["emission_years"] == [-1000 - ((i + 0.5)/side - 0.5) for i in range(side)]
    assert set(obs) == {"schema", "side", "noise_sd", "columns", "slabs"}
    assert obs["side"] == side and obs["noise_sd"] == noise
    metrics = read(folder, "validation")
    for group, samples, slabs in [("column", "columns", 1), ("slabs", "slabs", 4)]:
        check_scores(truth, obs[samples], read(folder, "reconstruction")[group],
                     read(folder, "uncertainty")[group], metrics[group], slabs, noise)
    if None in obs["columns"] or None in obs["slabs"]:
        assert metrics["voxel_rmse_gain"] is None
    else:
        close(metrics["voxel_rmse_gain"], metrics["column"]["voxel_rmse"] - metrics["slabs"]["voxel_rmse"])
    return metrics


def blind_check(folder):
    obs = read(folder, "observations")
    with tempfile.TemporaryDirectory() as work:
        blind = Path(work)
        def infer(data, code=0):
            (blind / "x.json").write_text(json.dumps(data))
            result = invoke(blind, "infer", "x.json", code=code)
            assert list(blind.iterdir()) == [blind / "x.json"]
            return result
        base = infer(obs)
        assert base == {name: read(folder, name) for name in ("reconstruction", "uncertainty")}
        for source, changed, other in [("columns", "column", "slabs"), ("slabs", "slabs", "column")]:
            altered = infer({**obs, source: [None] * len(obs[source])})
            for name in base:
                assert altered[name][changed] != base[name][changed]
                assert altered[name][other] == base[name][other]
        for patch in [dict(schema="bad"), dict(seed=42), dict(truth=[]), dict(noise_sd=-1),
                      dict(columns=[]), dict(slabs=None), dict(side=0)]:
            infer({**obs, **patch}, 2)
        zeros = dict(obs, columns=[0]*len(obs["columns"]), slabs=[0]*len(obs["slabs"]), noise_sd=0)
        empty = infer(zeros)
        assert set(empty["reconstruction"]["slabs"]["normalized_slab_intensity"]) == {None}
        assert set(empty["uncertainty"]["slabs"]["status"]) == {"EXACT"}
        zeros["columns"][0] = -0.01
        infer(zeros, 2)


with tempfile.TemporaryDirectory() as work:
    root = Path(work)
    for name in scenes:
        out = root / name
        response = invoke(root, "run", "--universe", name, "--grid", 16, "--noise", 0,
                          "--seed", 42, "--output", out)
        assert response["repetitions"] == 1 and read(out, "experiment")["request"]["universe"] == name
        check_seal(out)
        metrics = check_trial(out, 16, 0)
        assert metrics["voxel_rmse_gain"] >= -1e-12
        assert metrics["slabs"]["slab_coverage95"] == 1
        assert read(out, "scores") == [metrics]

    out = root / "noisy"
    flags = ["--grid", 32, "--noise", 0.05, "--missing", 0.2, "--seed", 42]
    invoke(root, "run", *flags, "--output", out, "--repetitions", 2)
    second = out / "repeat-002"
    check_seal(out)
    scores = [check_trial(folder, 32, 0.05) for folder in (out, second)]
    assert scores == read(out, "scores") and scores[0] != scores[1]
    assert all(0 < row["slabs"]["supported_fraction"] < 1 for row in scores)
    assert len(read(out, "performance")["trials"]) == 2
    blind_check(out)
    repeat = root / "single"
    invoke(root, "run", "--grid", 32, "--noise", 0.05, "--missing", 0.2, "--seed", 43,
           "--machine", "gpu-model", "--output", repeat)
    for file in ("ground-truth", "observations", "reconstruction", "uncertainty", "validation"):
        assert read(repeat, file) == read(second, file)
    original = (out / "SHA256SUMS").read_bytes()
    invoke(root, "run", "--output", out, code=2)
    check_seal(out)
    assert (out / "SHA256SUMS").read_bytes() == original
    unknown = root / "unknown"
    invoke(root, "run", "--grid", 16, "--missing", 1, "--machine", "local-model", "--output", unknown)
    assert check_trial(unknown, 16, 0.05)["slabs"]["measured"] == 0
    assert "UNKNOWN" in (unknown / "REPORT.md").read_text()
    for bad in [("--grid", 8), ("--universe", "alien"), ("--grid", 16, "--grid", 32),
                ("--noise", "NaN"), ("--missing", 1.1), ("--machine", "fake"),
                ("--repetitions", 0), ("--distance", "1000"), ("--distance", "0.5ly"),
                ("--seed", 2**31-1, "--repetitions", 2), ("--unknown", 1)]:
        invoke(root, "run", "--output", root / "invalid", *bad, code=2)
        assert not (root / "invalid").exists()

print("PASS volume CLI independent scores, blindness, uncertainty, repeated trials, unknowns and integrity")
