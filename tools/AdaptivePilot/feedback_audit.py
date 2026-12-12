"""Audit the matched planning experiment using the original training exposures."""
import csv
import hashlib
from pathlib import Path
import sys

import numpy as np
from audit import audit_draws, ORDERS, verify_hashes
from policy_audit import load_policy, POLICY, possibilities, preferred, score, update

SHAPES = {"Final": (48, 4), "Lookahead": (12, 4), "Immediate": (12, 4), "OpenLoop": (12, 16)}
LOCK = "8d4a2d95fc66f21ec393444cbe18dd4f7ff96270960a3e87284305f5d67a353c"


def empty():
    return {p: np.zeros((*shape, 2), dtype=np.int64) for p, shape in SHAPES.items()}


def load_plan(path):
    assert hashlib.sha256(path.read_bytes()).hexdigest() == LOCK
    plan = empty()
    with path.open() as f:
        rows = csv.reader(f)
        assert next(rows) == ["method", "state", "action", "visits", "reward"]
        for p, tab in plan.items():
            for i, j in np.ndindex(tab.shape[:2]):
                method, row, action, count, value = next(rows)
                assert (method, int(row), int(action)) == (p, i, j)
                tab[i, j] = int(count), int(value)
        assert not list(rows)
    return plan


def training(root, train):
    verify_hashes(root)
    verify_hashes(train)
    expected = load_plan(root / "planning.csv")
    rebuilt = empty()
    fmt = np.dtype([("inputs", "<i4", (2, 9, 2)), ("trace", "u1", (3, 5))])
    data = np.fromfile(train / "fit0.bin", dtype=fmt).reshape(8192, 27)["inputs"]
    for stage in range(2):
        for cell, tape in enumerate(data[4096*stage:4096*(stage+1)].swapaxes(0, 1)):
            winner = (1, 2, 0)[cell % 3]
            states, _, short, outcomes = possibilities(tape)
            initial = states[:, 0]
            reward = score(outcomes[:, :16], winner)
            for i in range(4):
                child = states[:, 1+i] - 12
                if stage == 0:
                    for j in range(4):
                        update(rebuilt["Final"], child, j, reward[:, 4*i+j])
                else:
                    use = preferred(rebuilt["Final"])[child]
                    final = reward[np.arange(len(tape)), 4*i+use]
                    update(rebuilt["Lookahead"], initial, i, final)
                    update(rebuilt["Immediate"], initial, i, score(short[:, i], winner))
                    for j in range(4):
                        update(rebuilt["OpenLoop"], initial, 4*i+j, reward[:, 4*i+j])
    for method, v in rebuilt.items():
        np.testing.assert_array_equal(v, expected[method])
        print(method, "min visits", np.min(v[:, :, 0]), "chosen", preferred(v).tolist())


METHODS = ["Lookahead", "Locked", "Immediate", "OpenLoop", "RatePair", "ScienceOnly",
           "Myopic", "MonteCarlo"]


def feedback_data(root):
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("trace", "u1", (8, 2)), ("any", "u1")])
    data = root / "feedback.bin"
    assert data.stat().st_size == dtype.itemsize * 63 * 32768
    return np.memmap(data, dtype, "r", shape=(63, 32768))


def audit_feedback(root):
    verify_hashes(root)
    assert (root / "inputs.sha256").read_text().splitlines() == [
        POLICY + "  policy.csv", LOCK + "  planning.csv"]
    evidence = Path(__file__).resolve().parents[2] / "docs/evidence"
    plan = load_plan(evidence / "feedback-v1/planning.csv")
    v1 = load_policy(evidence / "adaptive-v1/policy.csv")
    # The locked rule picks a terminal action for every (initial state, first action).
    locked = preferred(plan["OpenLoop"].reshape(48, 4, 2)).reshape(12, 4)
    data = feedback_data(root)
    with (root / "feedback.csv").open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 63*8
    diagnostics = []
    for cell, block in enumerate(data):
        tape = block["inputs"]
        diagnostics.append(audit_draws(tape, cell, "feedback"))
        state, _, _, answers = possibilities(tape)
        first = state[:, 0]
        group = first // 4
        idx = np.arange(len(tape))
        result = {}
        for key in ["Lookahead", "Immediate"]:
            a = preferred(plan[key])[first]
            b = preferred(plan["Final"])[state[idx, 1+a] - 12]
            result[key] = 4*a+b
            if key == "Lookahead":
                result["Locked"] = 4*a+locked[first, a]
        result["OpenLoop"] = preferred(plan["OpenLoop"])[first]
        result["RatePair"] = np.choose(group, [1, 8, 13])
        result["ScienceOnly"] = np.choose(group, [1, 0, 5])
        for key in ["Myopic", "MonteCarlo"]:
            table = preferred(v1[key])
            a = table[first]
            result[key] = 4*a + table[state[idx, 1+a]]
        schedules = np.column_stack([result[k] for k in METHODS])
        np.testing.assert_array_equal(schedules[:, 0] // 4, schedules[:, 1] // 4)
        chosen = answers[idx[:, None], schedules]
        np.testing.assert_array_equal(block["trace"][:, :, 0], schedules)
        np.testing.assert_array_equal(block["trace"][:, :, 1], chosen)
        possible = (answers == cell % 3 + 1).any(axis=1)  # tie maps to 3, never a winner
        np.testing.assert_array_equal(block["any"], possible)
        for i, method in enumerate(METHODS):
            unknown, a, b = np.bincount(chosen[:, i], minlength=3)
            row = [cell, ORDERS[cell % 3], method, a, b, unknown, possible.sum()]
            assert list(rows[8*cell + i].values()) == list(map(str, row))
    z, zv = np.max(diagnostics, axis=0)
    print(f"PASS {data.size:,} paired sessions and ceilings, {data.size * 8:,} decisions")
    print(f"Maximum absolute standardized mean {z:.4f}, variance {zv:.4f}")
    assert z < 5.5 and zv < 5.5


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    if len(sys.argv) == 3:
        training(Path(sys.argv[1]), Path(sys.argv[2]))
    else:
        audit_feedback(Path(sys.argv[1]))
