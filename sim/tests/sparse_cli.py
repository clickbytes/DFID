"""B1 black-box controls with development seeds only. No new budget study is run."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
cli = Path(os.environ.get("DFID_TEST_CLI", root / "dfid")).resolve()
protocol = root / "protocols/depth-budget-v1.json"


def invoke(folder, *args, error=False):
    p = subprocess.run([cli, "experiment", *map(str, args)], cwd=folder, text=True,
                       capture_output=True, timeout=30)
    assert p.returncode == (2 if error else 0), (args, p.returncode, p.stderr)
    if error:
        assert not p.stdout and p.stderr
        return p.stderr
    return json.loads(p.stdout)


def close(x, y):
    assert math.isclose(x, y, rel_tol=2e-10, abs_tol=2e-11), (x, y)


def hash_bytes(raw):
    return hashlib.sha256(raw).hexdigest()


def generate(noise, missing, seed):
    # Destroy the entire generator directory before starting the inference process.
    with tempfile.TemporaryDirectory() as work:
        source = Path(work)
        invoke(source, "run", "--universe", "gaussian-cloud", "--grid", 16,
               "--noise", noise, "--missing", missing, "--seed", seed, "--output", "run")
        raw = (source / "run/observations.json").read_bytes()
        hashes = dict(line.split("  ")[::-1]
                      for line in (source / "run/SHA256SUMS").read_text().splitlines())
        assert hash_bytes(raw) == hashes["observations.json"]
        return raw


def blind(raw, error=False):
    if not isinstance(raw, bytes):
        raw = json.dumps(raw).encode()
    with tempfile.TemporaryDirectory() as work:
        folder = Path(work)
        path = folder / "x.json"
        path.write_bytes(raw)
        output = invoke(folder, "sparse", path.name, error=error)
        assert list(folder.iterdir()) == [path]
        assert hash_bytes(path.read_bytes()) == hash_bytes(raw)
        return output


def integral(x, sd, end):
    # Gaussian probability and first moment on [0,end] using the Python math library.
    a, b = -x / sd, (end - x) / sd
    def tail(t):
        return math.erfc(t / math.sqrt(2)) / 2
    mass = tail(a) - tail(b) if a >= 0 else tail(-b) - tail(-a)
    moment = x * mass + sd * (math.exp(-a*a/2) - math.exp(-b*b/2)) / math.sqrt(2*math.pi)
    return mass, moment


def audit(data, output, channel):
    w = output[channel]["weight"]
    assert 0 < w < 1 and output[channel]["iterations"] == 48
    sd = data["noise_sd"]
    readings = data["columns" if channel == "column" else "slabs"]
    mean = output["reconstruction"][channel]["mean"]
    uncertainty = output["uncertainty"][channel]
    assert len(mean) == len(readings) == len(uncertainty["status"])
    derivatives = []
    for i, x in enumerate(readings):
        lo, hi = uncertainty["lower95"][i], uncertainty["upper95"][i]
        if x is None:
            assert uncertainty["status"][i] == "MISSING" and mean[i] is lo is hi is None
            continue
        assert uncertainty["status"][i] == "INFERRED_DEPTH_UNRESOLVED"
        narrow, narrow_first = integral(x, sd, 0.01)
        broad, broad_first = integral(x, sd, 1)
        evidence = 100*w*narrow + (1-w)*broad
        derivatives.append((100*narrow - broad) / evidence)
        close(mean[i], (100*w*narrow_first + (1-w)*broad_first) / evidence)
        assert 0 <= lo < hi <= 1
        for endpoint, expected in ((lo, 0.025), (hi, 0.975)):
            area = (100*w*integral(x, sd, min(endpoint, 0.01))[0]
                    + (1-w)*integral(x, sd, endpoint)[0])
            close(area / evidence, expected)
    # Strictly concave marginal likelihood for this fixture. A zero score identifies the fit.
    assert abs(math.fsum(derivatives) / len(derivatives)) < 1e-10


def channels(fit, name):
    return fit[name], fit["reconstruction"][name], fit["uncertainty"][name]


def sparse_checks():
    raw = generate(0.05, 0.15, 700)
    data = json.loads(raw)
    output = blind(raw)
    assert output["schema"] == "dfid-sparse-fit/1" and output == blind(raw)
    for channel in ("column", "slabs"):
        audit(data, output, channel)
    assert output["column"]["weight"] != output["slabs"]["weight"]
    # Replacing one complete channel must leave the other channel byte-equivalent in value.
    changed = blind(dict(data, slabs=[0.8] * 1024))
    assert changed["slabs"] == dict(weight=0, iterations=0)
    assert channels(changed, "column") == channels(output, "column")
    changed = blind(dict(data, columns=[0] * 256))
    assert changed["column"] == dict(weight=1, iterations=0)
    assert channels(changed, "slabs") == channels(output, "slabs")

    exact = json.loads(generate(0, 0, 701))
    missing = blind(generate(0.05, 1, 702))
    result = blind(exact)
    for name, key in [("column", "columns"), ("slabs", "slabs")]:
        values = exact[key]
        assert result[name] == missing[name] == dict(weight=None, iterations=0)
        assert result["reconstruction"][name]["mean"] == values
        assert result["uncertainty"][name]["lower95"] == result["uncertainty"][name]["upper95"] == values
        assert missing["reconstruction"][name]["mean"] == [None] * len(values)
        assert missing["uncertainty"][name]["status"] == ["MISSING"] * len(values)

    for patch in [dict(schema="dfid-volume-readings/2"), dict(seed=700), dict(truth=[]),
                  dict(scenario="uniform"), dict(side=8), dict(columns=None), dict(slabs=[0]),
                  dict(noise_sd=-1), dict(noise_sd=0.01), dict(noise_sd=0.26),
                  dict(columns=[-4.1] * 256), dict(slabs=[5.1] * 1024)]:
        blind(data | patch, error=True)
    blind(dict(exact, columns=[1.01] * 256), error=True)
    blind({k: v for k, v in data.items() if k != "slabs"}, error=True)
    blind(b'{"side":16,' + raw[1:], error=True)
    blind(b'{bad', error=True)


def allocation_checks(folder):
    for sd, setup, fraction, budget in [(0.05, 0, 0, 1), (0.05, 0.05, 0.25, 1),
                                       (0.1, 0.1, 1, 4), (0.025, 0.3, 0.8, 2)]:
        plan = invoke(folder, "allocation", sd, setup, fraction, budget)
        for key, n in [("column", 1), ("four", 4)]:
            arm = plan[key]
            t = budget/n - setup
            shot = sd**2 * (1-fraction) / t
            read = sd**2 * fraction / t**2
            assert arm["slabs"] == n
            close(arm["setup_total"], n*setup)
            close(arm["exposure_per_reading"], t)
            close(arm["shot_variance"], shot)
            close(arm["read_variance"], read)
            close(arm["noise_sd"], math.sqrt(shot+read))
            close(arm["column_equivalent_sd"], math.sqrt((shot+read)/n))
        t = plan["required_four_budget"]/4 - setup
        assert t > 0
        close(sd*math.sqrt((1-fraction)/t + fraction/t**2)/2, plan["column"]["noise_sd"])
    for args in [(0, 0, 0, 1), (1, -1, 0, 1), (1, 0, 1.1, 1), (1, 0, -0.1, 1),
                 (1, 0.25, 0, 1), (1, 0, 1, 0), ("NaN", 0, 0, 1), (1, 0, 0, "Infinity")]:
        invoke(folder, "allocation", *args, error=True)


def budget_guards(folder):
    changed = folder / "modified.json"
    changed.write_text(json.dumps(dict(json.loads(protocol.read_bytes()), first_seed=703, count=1)))
    existing = folder / "reserved"
    existing.mkdir()
    sentinel = existing / "keep"
    sentinel.write_bytes(b"untouched")
    before = {p: p.read_bytes() if p.is_file() else None for p in folder.rglob("*")}
    message = invoke(folder, "budget", changed, "fresh", error=True)
    assert "frozen" in message
    # The unmodified protocol is only submitted against an existing, protected directory.
    message = invoke(folder, "budget", protocol, existing, error=True)
    assert "new output directory" in message
    assert {p: p.read_bytes() if p.is_file() else None for p in folder.rglob("*")} == before


sparse_checks()
with tempfile.TemporaryDirectory() as work:
    allocation_checks(Path(work))
    budget_guards(Path(work))
print("PASS blind sparse CLI, separate fits, likelihood, intervals, allocation and budget guards")
