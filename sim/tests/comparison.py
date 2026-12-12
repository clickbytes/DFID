"""A virtual capacity choice must never alter data or estimator results."""
from hashlib import sha256
import json
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
sweep = json.loads((root / "evidence/tiling-v1/sweep.json").read_bytes())
reference = json.loads((root / "protocols/placement-v1.json").read_bytes())


def execute(*args, error=False):
    p = subprocess.run([root / "dfid", "experiment", *map(str, args)], cwd=cwd,
                       capture_output=True, timeout=30)
    assert p.returncode == (2 if error else 0), (args, p.returncode, p.stderr)
    if error:
        assert not p.stdout and p.stderr
        return
    return json.loads(p.stdout)


def compare(name, *args):
    out = cwd / name
    result = execute("compare", *args, "--output", name)
    assert result == {"directory": name, "report": name + "/REPORT.md"}
    expected = {p.name: sha256(p.read_bytes()).hexdigest() for p in out.iterdir() if p.name != "SHA256SUMS"}
    found = {line[66:]: line[:64] for line in (out / "SHA256SUMS").read_text().splitlines()}
    assert expected == found
    placement = json.loads((out / "placement.json").read_bytes())
    assert placement["hardware_ranking"] is None
    size = placement["protocol"]["bank_working_bytes"]
    assert placement["protocol"] == dict(reference, bank_working_bytes=size)
    exp = json.loads((out / "experiment.json").read_bytes())
    assert exp["protocol_sha256"] == expected["config.json"]
    assert exp["protocol"] == json.loads((out / "config.json").read_bytes())
    n = exp["protocol"]["side"]
    assert placement["placements"] == [r for r in sweep["rows"] if
                                        (r["side"], r["bank_working_bytes"]) == (n, size)]
    assert "Virtual placement" in (out / "REPORT.md").read_text()
    return expected, exp


with tempfile.TemporaryDirectory() as work:
    cwd = Path(work)
    args = ["--universe", "moving-cloud", "--grid", 128, "--distance", "900ly",
            "--seed", 707, "--reception-year", 5, "--budget", 1, "--setup", .05, "--read-fraction", .25]
    base, experiment = compare("base", *args)
    assert experiment["protocol"]["distance_ly"] == 900 and experiment["protocol"]["reception_year"] == 5
    assert abs(experiment["four"]["noise_sd"]**2 - .025) < 1e-14
    tiny, _ = compare("fallback", *args, "--bank-bytes", 128)
    larger, _ = compare("full", *args, "--bank-bytes", 262144)
    for artifact in ("config.json", "experiment.json", "scores.json", "validation.json"):
        assert base[artifact] == tiny[artifact] == larger[artifact]
    assert len({r["placement.json"] for r in (base, tiny, larger)}) == 3
    execute("planes", "base/config.json", "replay")
    assert base["scores.json"] == sha256((cwd/"replay/scores.json").read_bytes()).hexdigest()
    _, all_scenes = compare("many", "--universe", "all", "--grid", 16, "--seed", 709)
    assert len(all_scenes["protocol"]["scenes"]) == 6
    execute("compare", "--output", "base", error=True)
    assert base["scores.json"] == sha256((cwd/"base/scores.json").read_bytes()).hexdigest()
    for flags in [("--grid", 512), ("--universe", "x"), ("--grid", 16, "--grid", 16),
                  ("--budget", 0), ("--bank-bytes", 0), ("--reference-sd", "NaN"),
                  ("--reference-sd", .001), ("--read-fraction", -1), ("--setup", .25),
                  ("--distance", "1000"), ("--noise", .1), ("--seed",)]:
        execute("compare", *flags, "--output", "invalid", error=True)
        assert not any(p.name.startswith("invalid") for p in cwd.iterdir())
print("PASS independent virtual capacity, frozen tiling parity, scientific replay and invalid comparison options")
