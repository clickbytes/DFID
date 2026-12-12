"""Recompute the .NET training tables or policy comparisons from archived counts."""
import csv
import hashlib
from pathlib import Path
import struct
import sys

import numpy as np
from audit import ORDERS, audit_draws, estimate, rank, verify_hashes

LEARNERS = ["MonteCarlo", "Penalty1", "Penalty12", "Repeat1", "Repeat2"]
SPLITS = ["Equal", "LongA", "LongB", "HigherBackground", "RateSplit", "LearnedSplit"]
PAIRS = [f"Fixed{i}{j}" for i in range(4) for j in range(4)]
METHODS = SPLITS + PAIRS + ["RatePair", "LearnedPair", "Variance", "Myopic"] + LEARNERS
TABLES = {"LearnedSplit": (3, 3), "LearnedPair": (3, 16),
          **{p: (60, 4) for p in ["Myopic"] + LEARNERS}}
POLICY = "5b66e5fc5bc233b4b3168a630467e8b03434af6f2d7188583320b26f1d14c6e2"


def tables():
    return {p: np.zeros((*shape, 2), dtype=np.int64) for p, shape in TABLES.items()}


def load_policy(path):
    assert hashlib.sha256(path.read_bytes()).hexdigest() == POLICY, "Policy changed"
    result = tables()
    with path.open() as f:
        rows = csv.reader(f)
        assert next(rows) == ["method", "state", "action", "visits", "reward"]
        for p, tab in result.items():
            for r, a in np.ndindex(tab.shape[:2]):
                method, row, action, visits, reward = next(rows)
                assert (method, int(row), int(action)) == (p, r, a)
                tab[r, a] = int(visits), int(reward)
        assert not list(rows)
    return result


def preferred(table):
    visits, returns = table.transpose(2, 0, 1)
    assert np.min(visits) > 0, "Frozen training should cover all actions"
    return np.argmax(returns / visits, axis=1)


def observe(y, actions, science_scale=1, blank_scale=1):
    # Rebuild prefixes by counting visits to each action. No action order logic
    # or index function is shared with the research executable.
    stats, rates, reductions = [], [], []
    for side in range(2):
        science_steps = actions.count(side)
        blank_steps = actions.count(side+2)
        s, b = 624 * (1+science_steps) * science_scale, (537 + 624 * blank_steps) * blank_scale
        science = y[:, side, 2*science_steps]
        blank = y[:, side, 6+blank_steps]
        m, v = estimate(science, blank, s, b, "Measured", None)
        stats.append((m, v))
        rates.append(blank.sum(1)/b)
        # The two pieces of the linearised variance at the current fit.
        rate = science.sum(1)/s - blank.sum(1)/b
        terms = []
        for exposure, t in ((science, s), (blank, b)):
            plus, minus = exposure.T
            var = (plus*(1-m)**2 + minus*(1+m)**2)/(t*rate)**2
            terms.append(var * (1 - t / (t + 624)))
        reductions.append(terms)
    (ma, va), (mb, vb) = stats
    z = np.abs(ma-mb)/np.sqrt(va+vb)
    assert np.isfinite(z).all() and (np.maximum(abs(ma), abs(mb)) <= 1).all()
    group = np.select([rates[0]-rates[1] > 12.5, rates[1]-rates[0] > 12.5], [1, 2], default=0)
    state = group*4 + np.digitize(z, [1, 2, 3])
    if actions:
        state += 12*(1+actions[0])
    greedy = np.argmax(np.stack(reductions).reshape(4, -1)[[0, 2, 1, 3]], axis=0)
    return state, greedy, rank(*stats)


def possibilities(y):
    n = len(y)
    states = np.empty((n, 5), int)
    variance = np.empty_like(states)
    outcomes = np.empty((n, 19), int)
    short = np.empty((n, 4), int)
    states[:, 0], variance[:, 0], _ = observe(y, ())
    for i in range(4):
        states[:, i+1], variance[:, i+1], short[:, i] = observe(y, (i,))
        for j in range(4):
            outcomes[:, 4*i+j] = observe(y, (i, j))[2]
    for code, slots in enumerate(((3, 3), (5, 1), (1, 5))):
        stats = [estimate(y[:, side, index], y[:, side, 6],
                          (1+index)*313.25, 537, "Measured", None)
                 for side, index in enumerate(slots)]
        outcomes[:, 16+code] = rank(*stats)
    return states, variance, short, outcomes


def audited_plans(y, optimum):
    states, variance, _, outcomes = possibilities(y)
    idx = np.arange(len(y))
    group = states[:, 0] // 4
    blank_diff = y[:, 0, 6].sum(1) - y[:, 1, 6].sum(1)
    higher = np.select([blank_diff > 0, blank_diff < 0], [1, 2], default=0)
    result = {}
    for plan, key in enumerate(SPLITS[:3]):
        result[key] = np.full(len(y), 16+plan)
    result["HigherBackground"] = 16+higher
    result["RateSplit"] = 16+group
    result["LearnedSplit"] = 16+optimum["LearnedSplit"][group]
    for plan, key in enumerate(PAIRS):
        result[key] = np.full(len(y), plan)
    result["RatePair"] = np.choose(group, [1, 8, 13])
    result["LearnedPair"] = optimum["LearnedPair"][group]
    for key in ["Variance", "Myopic"] + LEARNERS:
        lookup = variance if key == "Variance" else optimum[key][states]
        first = lookup[:, 0]
        result[key] = 4*first + lookup[idx, 1+first]
    plans = np.column_stack([result[k] for k in METHODS])
    return plans, outcomes[idx[:, None], plans]


def comparison(root, phase, n, broad=False):
    policy = load_policy(Path(__file__).resolve().parents[2] / "docs/evidence/adaptive-v1/policy.csv")
    assert (root / "policy.sha256").read_text() == POLICY+"\n"
    optimum = {p: preferred(v) for p, v in policy.items()}
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("decisions", "u1", (len(METHODS), 2))])
    data = np.fromfile(root / f"{phase}.bin", dtype=dtype).reshape(27, n)
    with (root / f"{phase}.csv").open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 27 * len(METHODS)
    diagnostics = []
    for cell, block in enumerate(data):
        tape = block["inputs"]
        diagnostics.append(audit_draws(tape, cell, phase, broad))
        plans, outcomes = audited_plans(tape, optimum)
        np.testing.assert_array_equal(block["decisions"][:, :, 0], plans)
        np.testing.assert_array_equal(block["decisions"][:, :, 1], outcomes)
        for i, method in enumerate(METHODS):
            unknown, a, b = np.bincount(outcomes[:, i], minlength=3)
            counts = np.bincount(plans[:, i], minlength=19)
            expected = list(map(str, [cell, ORDERS[cell % 3], method, a, b, unknown, *counts]))
            assert list(rows[cell*len(METHODS)+i].values()) == expected
    z, zv = np.max(diagnostics, axis=0)
    print(f"PASS {phase} {data.size:,} sessions, {data.size*len(METHODS):,} plans and decisions")
    print(f"Maximum absolute standardized mean {z:.4f}, variance {zv:.4f}")
    assert z < 5.5 and zv < 5.5


def score(decision, winner, penalty=4):
    return np.where(decision == 0, 0, np.where(decision == winner, 1, -penalty))


def update(tab, state, action, reward):
    np.add.at(tab[:, :, 0], (state, action), 1)
    np.add.at(tab[:, :, 1], (state, action), reward)


def check_exploration(data, replica, policies):
    # Recover the action draws without consulting the trajectory file.
    uniforms = np.empty((*data.shape, 4))
    for cell in range(27):
        key = hashlib.sha256(f"dfid-schedule/1|fit{replica}-actions|{cell}".encode()).digest()
        blocks = b"".join(hashlib.sha256(key + struct.pack("<Q", i)).digest()
                         for i in range(len(data)))
        uniforms[:, cell] = (np.frombuffer(blocks, "<u8").reshape(-1, 4) >> 11) / 2**53
    epsilon = np.repeat([1.0, .4, .1], [1024, 3072, 4096])
    explore = (uniforms[:, :, ::2] < epsilon[:, None, None]).ravel()
    chosen = (4*uniforms[:, :, 1::2]).astype(int).ravel()
    winners = np.tile([1, 2, 0], data.size // 3)
    for i, method in enumerate(policies):
        traces = data["trace"][:, :, i].reshape(-1, 5).astype(int)
        states = traces[:, [0, 2]].ravel()
        actions = traces[:, [1, 3]].ravel()
        rewards = np.repeat(score(traces[:, 4], winners,
                                  {"Penalty1": 1, "Penalty12": 12}.get(method, 4)), 2)
        np.testing.assert_array_equal(actions[explore], chosen[explore])
        for state in range(60):
            idx = np.flatnonzero(states == state)
            # Distinct states for the two steps make each earlier visit an earlier episode.
            touched = actions[idx, None] == np.arange(4)
            count = np.cumsum(touched, axis=0) - touched
            score_sum = np.cumsum(touched * rewards[idx, None], axis=0) - touched * rewards[idx, None]
            exploit = ~explore[idx]
            assert np.min(np.sum(count[exploit], axis=1)) > 0
            mean = np.divide(score_sum, count, out=np.full(count.shape, -np.inf), where=count > 0)
            np.testing.assert_array_equal(actions[idx][exploit], np.argmax(mean[exploit], axis=1))


def check_training(root):
    saved = load_policy(root / "policy.csv")
    rebuilt = tables()
    diagnostics = []
    for replica in range(3):
        policies = LEARNERS[:3] if replica == 0 else [LEARNERS[2+replica]]
        dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("trace", "u1", (len(policies), 5))])
        data = np.fromfile(root / f"fit{replica}.bin", dtype=dtype).reshape(8192, 27)
        check_exploration(data, replica, policies)
        for cell, block in enumerate(data.T):
            tape = block["inputs"]
            diagnostics.append(audit_draws(tape, cell, f"fit{replica}"))
            winner = (1, 2, 0)[cell % 3]
            states, variance, short, outcomes = possibilities(tape)
            if replica == 0:
                context = states[:, 0] // 4
                for i in range(4):
                    update(rebuilt["Myopic"], states[:, 0], i, score(short[:, i], winner))
                    if i < 3:
                        update(rebuilt["LearnedSplit"], context, i, score(outcomes[:, 16+i], winner))
                    for j in range(4):
                        reward = score(outcomes[:, i*4+j], winner)
                        update(rebuilt["Myopic"], states[:, i+1], j, reward)
                        update(rebuilt["LearnedPair"], context, i*4+j, reward)
            for i, name in enumerate(policies):
                first, a, second, b, result = block["trace"][:, i].T.astype(int)
                assert a.max() < 4 and b.max() < 4
                np.testing.assert_array_equal(first, states[:, 0])
                np.testing.assert_array_equal(second, states[np.arange(len(tape)), 1+a])
                np.testing.assert_array_equal(result, outcomes[np.arange(len(tape)), 4*a+b])
                reward = score(result, winner, {"Penalty1": 1, "Penalty12": 12}.get(name, 4))
                update(rebuilt[name], first, a, reward)
                update(rebuilt[name], second, b, reward)
    for name in TABLES:
        np.testing.assert_array_equal(saved[name], rebuilt[name])
        preferred(rebuilt[name])
    z, zv = np.max(diagnostics, axis=0)
    print(f"PASS training transcripts, rewards and all {sum(x.size//2 for x in saved.values())} entries")
    print(f"Maximum absolute standardized mean {z:.4f}, variance {zv:.4f}")
    assert z < 5.5 and zv < 5.5


def ambiguity(root):
    policy = load_policy(Path(__file__).resolve().parents[2] / "docs/evidence/adaptive-v1/policy.csv")
    dtype = np.dtype([("inputs", "<i4", (2, 9, 2)), ("trace", "u1", (3, 3))])
    data = np.fromfile(root / "ambiguous.bin", dtype=dtype)
    assert len(data) == 8192
    z, zv = audit_draws(data["inputs"], 0, "ambiguous")
    assert z < 5.5 and zv < 5.5
    schedules, decisions = audited_plans(data["inputs"], {k: preferred(v) for k, v in policy.items()})
    i = METHODS.index("MonteCarlo")
    with (root / "ambiguous.csv").open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 6
    for j in range(3):
        trace = data["trace"][:, j]
        np.testing.assert_array_equal(trace[:, 0], schedules[:, i])
        np.testing.assert_array_equal(trace[:, 1], 0)
        np.testing.assert_array_equal(trace[:, 2], decisions[:, i])
        for k, mode in enumerate(["declared", "mislabelled"]):
            unknown, a, b = np.bincount(trace[:, 1+k], minlength=3)
            assert list(rows[2*j+k].values()) == list(map(str, [ORDERS[j], mode, a, b, unknown]))
    print(f"PASS {len(data):,} coupled triples, mean z={z:.4f}, variance z={zv:.4f}")


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    root = Path(sys.argv[1])
    verify_hashes(root)
    if (root / "policy.csv").is_file():
        check_training(root)
    elif (root / "assess.bin").is_file():
        ambiguity(root)
        comparison(root, "assess", 32768)
        comparison(root, "wide", 32768, True)
    else:
        comparison(root, "select", 4096)
