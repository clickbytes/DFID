"""Independent numerical audit of the .NET research checker. Run on a fresh output directory."""
import csv
import hashlib
from pathlib import Path
import struct
import sys

import numpy as np
from scipy.special import ndtr
from scipy.stats import poisson

# The audit performs no policy fitting and never generates count-replication streams.
SPECTRAL_SHIFT = 0.0879266850015402
TIMES = np.array([624, 2.5, 621.5, 5, 619, 7.5, 537, 624, 624])
FRACTIONS = [(0.5, 0.5), (0.75, 0.25), (0.25, 0.75), (.6, .4), (.4, .6),
             (.5625, .4375), (.4375, .5625)]
ORDERS = ["NearA", "NearB", "Tie"]
ESTIMATORS = ["Measured", "Symmetric", "ExactFraction", "EqualFraction"]
SCHEDULES = ["Equal", "LongA", "LongB", "HigherBackground"]


def verify_hashes(root):
    entries = {}
    for line in (root / "SHA256SUMS").read_text().splitlines():
        digest, name = line.split("  ")
        assert name == Path(name).name and name not in entries
        entries[name] = digest
    assert set(entries) == {p.name for p in root.iterdir()} - {"SHA256SUMS"}
    for name, digest in entries.items():
        with (root / name).open("rb") as f:
            assert hashlib.file_digest(f, "sha256").hexdigest() == digest, name


def band_masses(center, sigma):
    edges = np.array([-np.inf, -2, 0, 2, np.inf])
    bands = np.diff(ndtr((edges - center) / sigma))
    return np.array([bands[0] + bands[2], bands[1] + bands[3]])


def means(cell, broad=False):
    low = (.125, SPECTRAL_SHIFT)
    high = (.25, -SPECTRAL_SHIFT)
    stars = [(low, high), (high, low), (low, (.125, -SPECTRAL_SHIFT))][cell % 3]
    delta = [0, .1, -.1][cell // 3 % 3]
    result = []
    for path, ((c, u), f) in enumerate(zip(stars, FRACTIONS[cell // 9], strict=True)):
        source = ((1-c)*band_masses(-1+u, 1) + (1+c)*band_masses(1+u, 1)) / 2
        blank = (1-f) * band_masses(delta * (-1)**path, 3 if broad else 2)
        rates = np.array([f * source + blank]*6 + [blank]*3)
        result.append(100 * TIMES[:, None] * rates)
    return np.array(result)


def increments(data):
    counts = data.astype(np.int64).copy()
    counts[:, :, 1:6] -= data[:, :, :5]
    counts[:, :, 7:9] -= data[:, :, 6:8]
    assert np.min(counts) >= 0
    return counts


def audit_draws(data, cell, phase, broad=False, model=None):
    samples = increments(data)
    expected = means(cell, broad) if model is None else model
    if phase == "ambiguous":
        expected = np.tile(TIMES[:, None] * np.array([[.5319134937672008, .4680865062327992]]), (2, 1, 1))
        expected[:, 6:] = TIMES[6:, None] * .25
        expected *= 100
    # Independent inverse CDF and stream implementation for beginning, middle and end.
    key = hashlib.sha256(f"dfid-schedule/1|{phase}|{cell}".encode()).digest()
    for trial in (0, 1, len(data)//2, len(data)-1):
        block = b"".join(hashlib.sha256(key + struct.pack("<Q", 9*trial+j)).digest()
                         for j in range(9))
        u = (np.frombuffer(block, "<u8") >> 11).astype(float).reshape(2, 9, 2) / 2**53
        np.testing.assert_array_equal(samples[trial], poisson.ppf(u, expected))
    z = (samples.mean(0) - expected) * np.sqrt(len(data) / expected)
    # Diagnostic under independent Poisson arrivals. No re-seeding on excursions.
    zv = (samples.var(0, ddof=1) - expected) / np.sqrt(expected/len(data) +
            2*expected**2/(len(data)-1))
    return np.abs(z).max(), np.abs(zv).max()


def estimate(science, blank, seconds, blank_seconds, mode, f):
    # Direct derivatives in the four primitive Poisson counts.
    x, y = science.T.astype(float)
    p, q = blank.T.astype(float)
    if mode in ("ExactFraction", "EqualFraction"):
        share = f if mode == "ExactFraction" else .5
        m = (x-y) / ((x+y) * share)
        v = (4*x*y) / ((x+y)**3 * share**2)
        return m, v
    scale = seconds / blank_seconds
    net = x+y - scale*(p+q)
    sym = mode == "Symmetric"
    m = (x-y if sym else x-y - scale*(p-q)) / net
    var = x*(1-m)**2 + y*(1+m)**2
    var += scale**2 * ((p+q)*m**2 if sym else p*(1-m)**2 + q*(1+m)**2)
    return np.where(net > 0, m, np.nan), var / net**2


def rank(a, b):
    ma, va = a
    mb, vb = b
    valid = (np.abs(ma) <= 1) & (np.abs(mb) <= 1)
    margin = .005637689664655 + 2.2 * np.sqrt(va + vb)
    return np.select([valid & (mb > ma+margin), valid & (ma > mb+margin)], [1, 2], default=0)


def fixed(root):
    n = 4096
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("outcomes", "u1", (4, 4))])
    data = np.fromfile(root / "fixed.bin", dtype=dtype).reshape(27, n)
    with (root / "fixed.csv").open() as f:
        csv_rows = list(csv.DictReader(f))
    assert len(csv_rows) == 27 * 16
    diagnostics = []
    for cell, block in enumerate(data):
        tape = block["inputs"]
        diagnostics.append(audit_draws(tape, cell, "fixed"))
        blank_a, blank_b = tape[:, 0, 6], tape[:, 1, 6]
        delta = np.sign(blank_a.sum(1) - blank_b.sum(1))
        for i, name in enumerate(SCHEDULES):
            longer_a = (0, 1, -1, delta)[i]
            for j, mode in enumerate(ESTIMATORS):
                estimates = []
                for path, f in enumerate(FRACTIONS[cell // 9]):
                    direction = (-1)**path * longer_a
                    science = tape[np.arange(n), path, 3+2*direction]
                    estimates.append(estimate(science, tape[:, path, 6],
                                              1253+626.5*direction, 537, mode, f))
                result = rank(*estimates)
                np.testing.assert_array_equal(block["outcomes"][:, i, j], result)
                unknown, a, b = np.bincount(result, minlength=3)
                expected = list(map(str, [cell, ORDERS[cell % 3], mode, name, a, b, unknown]))
                assert list(csv_rows[16*cell+4*i+j].values()) == expected
    z, zv = np.max(diagnostics, axis=0)
    print(f"PASS {data.size:,} sessions, {data.size*16:,} outcomes, {len(csv_rows)} tallies")
    print(f"Maximum absolute standardized mean {z:.4f}, variance {zv:.4f}")
    assert z < 5.5 and zv < 5.5


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    root = Path(sys.argv[1])
    verify_hashes(root)
    fixed(root)
