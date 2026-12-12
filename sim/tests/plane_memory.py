"""B8 Linux process memory comparison. Only 'capture' opens the study seeds."""
import argparse
from copy import deepcopy
from hashlib import sha256
import json
import os
from pathlib import Path
import platform
import re
import subprocess
import sys
import tempfile
from time import monotonic_ns

from plane_cli import check_archive, read

if not __debug__:
    raise RuntimeError("Run with Python assertions enabled.")

protocols = Path(__file__).resolve().parents[1] / "protocols"
frozen = "45ac71250978ddf8d14285c1bd5a607d0bcda5c5c1f59ad5b66d9a1f3e6d3c24"
raw = (protocols / "plane-memory-v1.json").read_bytes()
assert sha256(raw).hexdigest() == frozen
plan = json.loads(raw)
template = (protocols / plan["workload"]).read_bytes()
assert sha256(template).hexdigest() == plan["workload_sha256"]
arms = ("baseline", "candidate")
commits = dict(baseline=plan["baseline_commit"], candidate="c5c3c116ee6ce57745efdb833467b3dba7021935")


def encode(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":"), allow_nan=False).encode()


def digest(value):
    return sha256(encode(value)).hexdigest()


def settings(dev):
    workload = json.loads(template)
    del workload["seed"]
    if dev:
        workload["side"] = 16
    return dict(protocol=plan, protocol_sha256=frozen, workload=workload,
                seeds=list(range(700, 705)) if dev else plan["seeds"], development=dev)


def order(seed):
    return arms if seed % 2 == 0 else arms[::-1]


def verify_builds(builds, dev):
    assert set(builds) == set(arms)
    for build in builds.values():
        assert build["platform"].startswith("linux-") and build["runtime"]
        hashes = build["binary_sha256"]
        assert {"Application.dll", "Core.dll", "Machine.dll", "Simulation.dll", "dfid.dll"} <= hashes.keys()
        assert all(re.fullmatch("[0-9a-f]{64}", h) for h in hashes.values())
    a, b = builds["baseline"], builds["candidate"]
    assert a["runtime"] == b["runtime"] and a["platform"] == b["platform"]
    if dev:
        assert a == b
    else:
        for arm in arms:
            assert builds[arm]["build"].endswith("+" + commits[arm])
        assert a["binary_sha256"] != b["binary_sha256"]


def measure(cli, seed, arm, workload):
    with tempfile.TemporaryDirectory(prefix=f"planes-{seed}-{arm}-") as path:
        cwd = Path(path)
        config = cwd / "config.json"
        config.write_bytes(encode(dict(workload, seed=seed)))
        cmd = [cli, "experiment", "planes", config.name, "study"]
        # No pipe or polling helper can reap the child before wait4.
        with (cwd / "stdout").open("wb") as out:
            start = monotonic_ns()
            with subprocess.Popen(cmd, cwd=cwd, stdout=out) as proc:
                _, status, usage = os.wait4(proc.pid, 0)
                wall_ns = monotonic_ns() - start
                proc.returncode = os.waitstatus_to_exitcode(status)
                if proc.returncode:
                    raise subprocess.CalledProcessError(proc.returncode, cmd)
        folder = cwd / "study"
        check_archive(folder, config)
        experiment = read(folder, "experiment")
        provenance = experiment["provenance"]
        build = {k: provenance[k] for k in ("build", "runtime", "platform", "binary_sha256")}
        perf = read(folder, "performance")
        payloads = {name: (folder / name).read_bytes() for name in plan["equal_bytes"]}
        inference = [r.get("inference_bytes") for r in perf["scenes"]]
        row = dict(inference_max_bytes=None if all(v is None for v in inference) else max(inference),
                   seed=seed, arm=arm, build_sha256=digest(build),
                   config_sha256=experiment["protocol_sha256"],
                   peak_bytes=usage.ru_maxrss * 1024, internal_peak_bytes=perf["peak_bytes"],
                   projection_max_bytes=max(r["projection_bytes"] for r in perf["scenes"]),
                   wall_ns=wall_ns, sha256={k: sha256(v).hexdigest() for k, v in payloads.items()})
        return build, row, payloads


def capture(paths, dev):
    assert sys.platform == "linux" and sys.byteorder == "little"
    assert not any(key.upper().startswith(("DOTNET_GC", "COMPLUS_GC")) for key in os.environ)
    if not dev:
        assert not paths["baseline"].samefile(paths["candidate"])
        # Guard against stale builds before the first launch. Recheck actual CLI provenance below.
        for arm, path in paths.items():
            dll = path.parent / "src/Cli/bin/Release/net10.0/dfid.dll"
            assert ("+" + commits[arm]).encode() in dll.read_bytes(), f"Wrong Release build for {arm}"
    cfg = settings(dev)
    builds, rows, pairs = {}, [], []
    for seed in cfg["seeds"]:
        data, peaks = {}, {}
        for arm in order(seed):
            build, row, payloads = measure(paths[arm], seed, arm, cfg["workload"])
            assert builds.setdefault(arm, build) == build
            rows.append(row)
            data[arm] = payloads
            peaks[arm] = row["peak_bytes"]
        verify_builds(builds, dev)
        pairs.append(dict(seed=seed, equal_bytes=data["baseline"] == data["candidate"],
                          peak_passed=4 * peaks["candidate"] <= 3 * peaks["baseline"]))
    passed = all(pair["equal_bytes"] and pair["peak_passed"] for pair in pairs)
    report = dict(settings=cfg, host=dict(system=sys.platform, byteorder=sys.byteorder,
                  kernel=platform.release(), machine=platform.machine()), builds=builds,
                  rows=rows, pairs=pairs, passed=passed)
    return dict(report=report, report_sha256=digest(report))


def audit(record, dev=False):
    report = record["report"]
    assert record["report_sha256"] == digest(report)
    cfg = settings(dev)
    assert encode(report["settings"]) == encode(cfg)
    host = report["host"]
    assert host["system"] == "linux" and host["byteorder"] == "little"
    assert host["machine"] and host["kernel"]
    verify_builds(report["builds"], dev)
    rows = report["rows"]
    assert len(rows) == 2*len(cfg["seeds"]) and len(report["pairs"]) == len(cfg["seeds"])
    decisions = []
    baseline_scores = set()
    for i, seed in enumerate(cfg["seeds"]):
        expected = digest(dict(cfg["workload"], seed=seed))
        pair = rows[2*i:2*i+2]
        for j, r in enumerate(pair):
            arm = plan["even_seed_first" if seed % 2 == 0 else "odd_seed_first"]
            if j:
                arm = "baseline" if arm == "candidate" else "candidate"
            assert r["arm"] == arm and r["seed"] == seed and r["config_sha256"] == expected
            assert r["build_sha256"] == digest(report["builds"][arm])
            for key in ("peak_bytes", "internal_peak_bytes", "projection_max_bytes", "wall_ns"):
                assert type(r[key]) is int and r[key] > 0
            assert r["peak_bytes"] % 1024 == 0
            if not dev:
                if arm == "candidate":
                    assert type(r["inference_max_bytes"]) is int and r["inference_max_bytes"] > 0
                else:
                    assert r["inference_max_bytes"] is None
                assert r["projection_max_bytes"] < 8 * cfg["workload"]["side"]**3 // 4
            assert set(r["sha256"]) == set(plan["equal_bytes"])
            assert all(re.fullmatch("[0-9a-f]{64}", h) for h in r["sha256"].values())
        baseline, candidate = sorted(pair, key=lambda x: x["arm"])
        baseline_scores.add(baseline["sha256"]["scores.json"])
        equal = baseline["sha256"] == candidate["sha256"]
        saved = baseline["peak_bytes"] - candidate["peak_bytes"]
        reduced = 100 * saved >= plan["minimum_peak_reduction_percent"] * baseline["peak_bytes"]
        recorded = report["pairs"][i]
        assert recorded["seed"] == seed and recorded["equal_bytes"] is equal and recorded["peak_passed"] is reduced
        decisions.append(equal and reduced)
    assert len(baseline_scores) == len(cfg["seeds"])
    assert report["passed"] is all(decisions)


def negative_controls(record, dev):
    def rejected(edit):
        bad = deepcopy(record)
        edit(bad["report"])
        # Exercise semantic checks even with a recomputed outer checksum.
        bad["report_sha256"] = digest(bad["report"])
        try:
            audit(bad, dev)
        except AssertionError:
            return
        raise AssertionError("Invalid archive accepted")

    rejected(lambda r: r["rows"].pop())
    rejected(lambda r: r["rows"].reverse())
    rejected(lambda r: r["rows"][0].update(config_sha256=r["rows"][2]["config_sha256"]))
    rejected(lambda r: r["pairs"][0].update(equal_bytes=not r["pairs"][0]["equal_bytes"]))
    rejected(lambda r: r["pairs"][1].update(peak_passed=not r["pairs"][1]["peak_passed"]))
    rejected(lambda r: r.update(passed=not r["passed"]))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_subparsers(dest="mode", required=True)
    run = modes.add_parser("capture")
    for arm in arms:
        run.add_argument(arm, type=Path)
    modes.add_parser("development").add_argument("cli", type=Path)
    modes.add_parser("audit").add_argument("archive", type=Path)
    args = parser.parse_args()
    dev = args.mode == "development"
    if args.mode == "audit":
        record = json.loads(args.archive.read_bytes())
    else:
        paths = {arm: (args.cli if dev else getattr(args, arm)).resolve() for arm in arms}
        record = capture(paths, dev)
    audit(record, dev)
    negative_controls(record, dev)
    report = record["report"]
    if args.mode == "capture":
        print(encode(record).decode())
    else:
        if dev:
            assert all(p["equal_bytes"] for p in report["pairs"]) and not report["passed"]
        print("PASS B8 paired memory audit and corruption controls, reduction screen =", report["passed"])


if __name__ == "__main__":
    main()
