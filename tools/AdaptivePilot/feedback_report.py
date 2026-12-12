"""Simultaneous bounds for the second pilot. Use on an audited directory."""
import csv
from pathlib import Path
import sys

import numpy as np
from compare import limits
from feedback_audit import feedback_data, METHODS

COMPARISONS = [(0, 1), (0, 2), (0, 3), (0, 6), (4, 5)]
TAIL = .025 / (8*21*5 + 2*42*5 + 42)


def report(root, path):
    data = feedback_data(root)
    n = data.shape[1]
    actions = data["trace"][:, :, :, 0]
    answers = data["trace"][:, :, :, 1]
    correct = np.stack([answers[::3] == 1, answers[1::3] == 2], axis=1)
    wrong = np.stack([answers[::3] == 2, answers[1::3] == 1], axis=1)
    ties = answers[2::3] != 0
    bounds = []
    gains_supported = {}
    with path.open("x") as f:
        out = csv.writer(f, lineterminator="\n")
        out.writerow(["setting", "metric", "policy", "count", "opposite", "total",
                      "rate", "lower", "upper", "plan_changes", "answer_changes"])

        def rates(label, policy, count):
            lo, hi = limits(count, n, TAIL)
            for k, x in enumerate(count):
                out.writerow([k, label, policy, x, "", n, x/n, lo[k], hi[k], "", ""])
            return lo, hi

        for i, method in enumerate(METHODS):
            lows, highs = [], []
            for j, order in enumerate("AB"):
                lows.append(rates("correct"+order, method, correct[:, j, :, i].sum(1))[0])
                highs.append(rates("wrong"+order, method, wrong[:, j, :, i].sum(1))[1])
            highs.append(rates("tie", method, ties[:, :, i].sum(1))[1])
            passes = np.asarray(lows).min(0) >= .8
            passes &= np.asarray(highs).max(0) <= .05
            bounds.append(passes)
            print(method, "passed settings", np.flatnonzero(passes).tolist())
        for i, j in COMPARISONS:
            pair = METHODS[i]+"-"+METHODS[j]
            g = (correct[:, :, :, i] & ~correct[:, :, :, j]).sum(2)
            l = (correct[:, :, :, j] & ~correct[:, :, :, i]).sum(2)
            gl, gh = limits(g, n, TAIL)
            ll, lh = limits(l, n, TAIL)
            lo, hi = gl-lh, gh-ll
            changed = (actions[:, :, i] != actions[:, :, j]).sum(1)
            switched = (answers[:, :, i] != answers[:, :, j]).sum(1)
            worst = correct.sum(2).min(1)
            for k in range(21):
                for a, order in enumerate("AB"):
                    out.writerow([k, "change"+order, pair, g[k, a], l[k, a], n, (g[k, a]-l[k, a])/n,
                                  lo[k, a], hi[k, a], changed[3*k+a], switched[3*k+a]])
                out.writerow([k, "changeMinimum", pair, "", "", n, (worst[k, i]-worst[k, j])/n,
                              lo[k].min(), hi[k].max(), "", ""])
            print(pair, "positive", np.flatnonzero(lo.min(1) > 0).tolist(),
                  "negative", np.flatnonzero(hi.max(1) < 0).tolist())
            gains_supported[pair] = bool((lo.min(1) > 0).all())
        ceiling = data["any"].sum(1)
        for j, order in enumerate("AB"):
            upper = rates("ceiling"+order, "AnyPlan", ceiling[j::3])[1]
            print("Ceiling below 80%", order, np.flatnonzero(upper < .8).tolist())
    print("Meets accuracy targets and beats Myopic everywhere",
          bool(bounds[0].all() and gains_supported["Lookahead-Myopic"]))


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions required")
    report(Path(sys.argv[1]), Path(sys.argv[2]))
