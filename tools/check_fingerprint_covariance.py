#!/usr/bin/env python3
"""Replay a covariance-only sensitivity control through the existing S06 auditor."""
from copy import deepcopy
import json
from math import isclose
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

SIM = Path(__file__).resolve().parents[1] / "sim"


def main():
    source = json.loads((SIM / "protocols/s06-control.json").read_text())
    base = source["scenarios"][0]
    source["scenarios"] = []
    correlations = (0, 0.5, 0.75, 0.9, 1)
    for rho in correlations:
        scenario = deepcopy(base)
        scenario["id"] = f"rho-{rho}"
        for index, candidate in enumerate(scenario["candidates"]):
            weight = rho if index == 0 else 0
            candidate["cross_covariance"] = [
                [weight * x for x in row] for row in base["reference"]["covariance"]
            ]
        source["scenarios"].append(scenario)

    with TemporaryDirectory() as temp:
        path = Path(temp) / "covariance.json"
        path.write_text(json.dumps(source))
        result = json.loads(subprocess.check_output([SIM / "dfid", "rank-score", path]))
        source["scenarios"] = [source["scenarios"][i] for i in (0, 1, 3)]
        path.write_text(json.dumps(source))
        supported = json.loads(subprocess.check_output([SIM / "dfid", "rank-score", path]))
    assert supported["status"] == "UNSTABLE" and supported["stable_order"] is None
    assert result["status"] == "UNKNOWN" and result["stable_order"] is None
    expected_status = ("RANKED", "RANKED", "AMBIGUOUS", "RANKED", "UNKNOWN")
    expected_orders = (["A", "B", "C"], ["A", "B", "C"], None, ["B", "A", "C"], None)
    for rho, status, order, row in zip(correlations, expected_status, expected_orders, result["scenarios"]):
        scores = {score["id"]: score["distance_squared"] for score in row["scores"]}
        assert row["status"] == status
        if status != "AMBIGUOUS":
            assert row["order"] == order
        for key, value in (("B", 32/15), ("C", 128/15)):
            assert isclose(scores[key], value, rel_tol=1e-12)
        if rho == 1:
            assert scores["A"] is None
        else:
            assert isclose(scores["A"], (8/15)/(1-rho), rel_tol=1e-12)
        print(f"rho={rho:<4} {status:<9} {scores}")
    print("PASS covariance-only tie, rank reversal and singularity controls")


if __name__ == "__main__":
    main()
