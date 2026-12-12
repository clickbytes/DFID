"""Audit the matched planning experiment using the original training exposures."""
import csv
import hashlib
from pathlib import Path
import sys

import numpy as np
from audit import verify_hashes
from policy_audit import possibilities, preferred, score, update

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


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    training(Path(sys.argv[1]), Path(sys.argv[2]))
