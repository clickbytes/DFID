"""Generate the offline evidence snapshot or serve the live local viewer."""
import argparse
import hashlib
import json
import math
import mimetypes
import re
import subprocess
from tempfile import NamedTemporaryFile
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
FILES = ("index.html", "style.css", "catalog.js", "model.js", "viewer.js", "snapshot.js", "vendor/three.min.js")
STUDIES = json.loads((HERE / "studies.json").read_text())
ROUTES = {"/" + name: HERE / name for name in FILES}
ROUTES["/"] = HERE / "index.html"
EXTRA = ("docs/COMPUTE.md", "docs/PLACEMENT.md", "docs/TEMPORAL-RECONSTRUCTION.md",
         "docs/FINGERPRINTS.md", "FINDINGS.md")


def links(study):
    yield study["report"]
    if "code" in study:
        yield from study["code"]
        for field in ("protocol", "test", "result"):
            yield study[field]


def register(name):
    path = (ROOT / name).resolve()
    if not path.is_relative_to(ROOT) or not re.fullmatch(
        r"FINDINGS[.]md|docs/[A-Za-z0-9._-]+[.]md|sim/(src|tests|protocols|evidence)/[A-Za-z0-9_./-]+[.](cs|py|json)", name
    ) or ".." in Path(name).parts:
        raise ValueError(f"Unexpected study path {name}")
    ROUTES["/" + name] = path


for name in EXTRA:
    register(name)
for study in STUDIES.values():
    for name in links(study):
        register(name)


def summarize(key, data):
    if key == "S04":
        if data["schema"] != "dfid-s04-report/2":
            raise ValueError("Unexpected instrument report")
        return [[name, case["passed"]] for name, case in data["cases"].items()]
    if key == "S06":
        base = next(case for case in data["scenarios"] if case["scenario"] == "base")
        return [[row["id"], row["distance_squared"]] for row in base["scores"]]
    if key == "C3":
        return [[str(row["reference_sd"]), row["mean_gain"]] for row in data["contrasts"]
                if row["slabs"] == 4]
    if key == "M06":
        return [[f'{row["run"]["side"]}³', row["median_absolute_percentage_error"]]
                for row in data["holdout"]]
    if key == "A1":
        return [[f'{row["layout"]} · {row["order"]}', row["passed"]] for row in data["screens"]]
    if key == "M07":
        rows = []
        for row in data["rows"]:
            if row["slabs"] != 4:
                continue
            local = next(p for p in row["policies"] if p["policy"] == "fixed-local")
            base = next(r for r in local["reports"] if r["resource"] == "base")
            label = f'{row["side"]}³ · {base["fallback_tiles"]}/{row["workload"]["tiles"]}'
            rows.append([label, row["local_working_bytes"]])
        return rows
    if key == "S03":
        return [[row["method"], row["mean_brier"]] for row in data["cells"]
                if row["sd"] == data["primary_sd"]]
    if key == "C6":
        return [[f'{row["years"]} yr', row["complete_coverage"] * 100] for row in data]
    raise ValueError(f"No metric adapter for {key}")


def read_study(key, study):
    record = dict(study, hashes={}, errors=[], rows=[])
    for name in links(study):
        try:
            content = ROUTES["/" + name].read_bytes()
            if not content:
                raise ValueError("Empty file")
            digest = hashlib.sha256(content).hexdigest()
            record["hashes"][name] = digest
            if name == study.get("result"):
                manifest = (ROOT / name).with_name("SHA256SUMS")
                if manifest.exists():
                    entries = [line.split() for line in manifest.read_text().splitlines() if line.strip()]
                    expected = {Path(file).name: sha for sha, file in entries}
                    if expected.get(Path(name).name) != digest:
                        raise ValueError("Archive checksum mismatch")
                data = json.loads(content)
                rows = summarize(key, data)
                types = (bool,) if key in {"A1", "S04"} else (int, float)
                if not rows or any(type(value) not in types for _, value in rows):
                    raise ValueError("Missing or invalid metric")
                json.dumps(rows, allow_nan=False)
                if key == "C3":
                    grids = {row["side"]: row["mean_rmse"] for row in data["groups"]
                             if row["scene"] == "gaussian-cloud" and row["slabs"] == 4
                             and row["reference_sd"] == 0.005}
                    if set(grids) != {16, 32, 64} or not all(math.isfinite(v) for v in grids.values()):
                        raise ValueError("Missing or invalid C3 sampling grid")
                    record["grids"] = grids
                if key == "M07":
                    base = next(v for v in data["variants"] if v["resource"] == "base")
                    record["budget"] = int(base["parameters"]["bank_working_bytes"])
                decision = {"S04": "quality_passed", "M06": "qualified", "S03": "passed", "A1": "passed"}
                if key in decision:
                    passed = data[decision[key]]
                    if type(passed) is not bool:
                        raise ValueError("Invalid study decision")
                    record["passed"] = passed
                record["rows"] = rows
        except (OSError, KeyError, TypeError, ValueError, StopIteration, AttributeError) as error:
            record["errors"].append(f"{name} · {str(error) or 'Missing case'}")
    return record


def snapshot():
    output = {key: read_study(key, study) for key, study in STUDIES.items()}
    findings = {}
    if (ROOT / "FINDINGS.md").is_file():
        for line in (ROOT / "FINDINGS.md").read_text().splitlines():
            if re.match(r"[|] F[0-9]+ [|]", line):
                findings[line.split()[1]] = line
    for record in output.values():
        if "finding" in record:
            row = findings.get(record["finding"])
            if row:
                record["hashes"]["FINDINGS.md"] = hashlib.sha256(row.encode()).hexdigest()
            else:
                record["errors"].append("Missing finding " + record["finding"])
    return json.dumps(output, ensure_ascii=False, allow_nan=False, indent=2)


def export(check):
    payload = snapshot()
    errors = [error for record in json.loads(payload).values() for error in record["errors"]]
    errors.extend(f"Missing {path}" for path in EXTRA if not (ROOT / path).is_file())
    if errors:
        raise SystemExit("\n".join(errors))
    target = HERE / "snapshot.js"
    content = "const offlineData = " + payload + "\n"
    if check:
        subprocess.run(["node", str(HERE / "check.cjs")], check=True)
        if not target.is_file() or target.read_text() != content:
            raise SystemExit("Studio snapshot differs from the checkout. Review the mappings before refreshing.")
        print("Studio study links, archived results and offline snapshot verified.")
    else:
        with NamedTemporaryFile("w", dir=HERE, delete=False) as temp:
            temp.write(content)
        path = Path(temp.name)
        path.chmod(0o644)
        path.replace(target)


class Viewer(BaseHTTPRequestHandler):
    def do_GET(self):
        if self.path == "/evidence.json":
            body = snapshot().encode()
            mime = "application/json"
        elif self.path in ROUTES and ROUTES[self.path].is_file():
            path = ROUTES[self.path]
            body = path.read_bytes()
            mime = "text/plain" if path.suffix in (".md", ".py", ".cs") else mimetypes.guess_type(path)[0]
        else:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", mime + "; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Check Studio geometry, links and snapshot freshness")
    mode.add_argument("--snapshot", action="store_true", help="Update snapshot.js for file:// use")
    parser.add_argument("--host", default="127.0.0.1", help="Local interface address to listen on")
    parser.add_argument("--port", type=int, default=8765)
    options = parser.parse_args()
    if options.snapshot or options.check:
        export(options.check)
    else:
        with ThreadingHTTPServer((options.host, options.port), Viewer) as server:
            print(f"DFID Studio at http://{options.host}:{server.server_port}", flush=True)
            server.serve_forever()
