"""Independent resource study replay and simultaneous session intervals."""
import csv
from pathlib import Path
import sys

import numpy as np
from audit import audit_draws, band_masses, FRACTIONS, means, TIMES, verify_hashes
from compare import limits
from feedback_audit import LOCK, load_plan
from policy_audit import POLICY, load_policy, observe, preferred

N = 16384
METHODS = ["RatePair", "Myopic", "MonteCarlo", "Lookahead"]
TAIL = .025 / (18 * 4 * 30)


def conditions():
    for minutes in range(60, 106, 5):
        yield minutes, 1, 1, 0
    for factor in (1.5, 2, 3):
        yield 60, factor, 1, 0
    for factor in (1.5, 2, 3):
        yield 60, 1, factor, 0
    for drift in (1, -1):
        yield 90, 1, 1, drift


def exposure_model(cell, s, b, drift):
    model = means(cell)
    delta = [0, .1, -.1][cell // 3 % 3]
    for side, fraction in enumerate(FRACTIONS[cell // 9]):
        sign = (-1)**side
        old = band_masses(delta * sign, 2)
        new = band_masses((delta + .05*drift) * sign, 2)
        model[side, :6] += 100*(1-fraction)*TIMES[:6, None]*(new-old)
    model[:, :6] *= s
    model[:, 6:] *= b
    return model


def replay(tape, tables, s, b):
    initial = observe(tape, (), s, b)[0]
    group = initial // 4
    next_states = np.column_stack([observe(tape, (i,), s, b)[0] for i in range(4)])
    plans = [np.choose(group, [1, 8, 13])]
    for key in METHODS[1:]:
        a = tables[key][initial]
        state = next_states[np.arange(len(tape)), a]
        last = tables["Final"][state-12] if key == "Lookahead" else tables[key][state]
        plans.append(4*a+last)
    plans = np.column_stack(plans)
    assert np.all((0 <= plans) & (plans <= 15))
    result = np.full(plans.shape, -1)
    for code in np.unique(plans):
        row, col = np.where(plans == code)
        result[row, col] = observe(tape[row], divmod(int(code), 4), s, b)[2]
    return np.stack([plans, result], axis=-1)


def audit(root):
    verify_hashes(root)
    assert (root / "inputs.sha256").read_text().splitlines() == [
        POLICY + "  policy.csv", LOCK + "  planning.csv"]
    evidence = Path(__file__).resolve().parents[2] / "docs/evidence"
    tables = {**load_plan(evidence / "feedback-v1/planning.csv"),
              **load_policy(evidence / "adaptive-v1/policy.csv")}
    tables = {name: preferred(tab) for name, tab in tables.items()}
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("trace", "u1", (4, 2))])
    data = root / "budget.bin"
    assert data.stat().st_size == dtype.itemsize * 18 * 18 * N
    samples = np.memmap(data, dtype, "r", shape=(18, 18, N))
    with (root / "budget.csv").open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 18 * 18 * 4
    diag = []
    counts = np.zeros((18, 6, 3, 4, 3), dtype=int)
    for phase, (minutes, science, blank, drift) in enumerate(conditions()):
        s, b = np.array([science, blank]) * (minutes * 60 - 30) / 3570
        assert np.isclose(4*624*s/science + 2*537*b/blank + 30, minutes*60, rtol=0, atol=1e-8)
        for cell, block in enumerate(samples[phase], 9):
            y = block["inputs"]
            model = exposure_model(cell, s, b, drift)
            diag.append(audit_draws(y, cell, f"budget{phase}", model=model))
            decisions = replay(y, tables, s, b)
            np.testing.assert_array_equal(decisions, block["trace"])
            for i, method in enumerate(METHODS):
                unknown, a, other = np.bincount(decisions[:, i, 1], minlength=3)
                counts[phase, (cell-9)//3, cell % 3, i] = a, other, unknown
                want = [phase, minutes, science, blank, drift, cell, method, a, other, unknown]
                assert list(rows[phase*72+(cell-9)*4+i].values()) == list(map(str, want))
    z, zv = np.max(diag, axis=0)
    print(f"PASS {samples.size:,} sessions and {samples.size*4:,} decisions")
    print(f"Maximum absolute standardized mean {z:.4f}, variance {zv:.4f}")
    assert z < 5.5 and zv < 5.5
    return counts


def report(counts, path):
    with path.open("x") as f:
        out = csv.writer(f, lineterminator="\n")
        out.writerow(["phase", "setting", "metric", "policy", "count", "total", "rate", "lower", "upper"])
        for phase, condition in enumerate(conditions()):
            line = []
            for i, method in enumerate(METHODS):
                a, b, tie = counts[phase, :, :, i].transpose(1, 0, 2)
                x = np.column_stack([a[:, 0], b[:, 1], a[:, 1], b[:, 0], N-tie[:, 2]])
                lo, hi = limits(x, N, TAIL)
                for k, label in enumerate(["correctA", "correctB", "wrongA", "wrongB", "winnerOnTie"]):
                    for j in range(6):
                        out.writerow([phase, j, label, method, x[j, k], N, x[j, k]/N, lo[j, k], hi[j, k]])
                accept = lo[:, :2].min() >= .80 and hi[:, 2:].max() <= .05
                status = "pass" if accept else "miss"
                line.append(f"{method} {100*x[:, :2].min()/N:.2f} {status}")
            print(phase, condition, *line)


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    report(audit(Path(sys.argv[1])), Path(sys.argv[2]))
