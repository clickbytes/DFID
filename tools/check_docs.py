"""DFID concept structural checks, standard library only. Not a physics or rendering test."""
from pathlib import Path
import graphlib, json, math, re, sys, xml.etree.ElementTree as ET
root = Path(__file__).resolve().parents[1]
errors=[]
def check(ok, msg):
    if not ok: errors.append(msg)
def load(p): return json.loads((root/p).read_text(encoding="utf-8"))
def owned_files(pattern):
    """External Git checkouts and generated simulator outputs have independent lifecycles."""
    for path in root.rglob(pattern):
        parts = path.relative_to(root).parts
        if parts[0] in {"references", ".git"}:
            continue
        if parts[0] == "sim" and set(parts) & {"bin", "obj", "runs", ".dotnet"}:
            continue
        yield path

for p in owned_files("*.json"):
    try: json.loads(p.read_text(encoding="utf-8"))
    except Exception as e: errors.append(f"{p}: {e}")
for p in owned_files("*.svg"):
    try:
        e=ET.parse(p).getroot()
        ns="{http://www.w3.org/2000/svg}"
        check(e.tag==ns+"svg" and "viewBox" in e.attrib, f"{p}: SVG root")
        check(e.find(ns+"title") is not None and e.find(ns+"desc") is not None, f"{p}: accessibility")
        check(not any(x.tag in (ns+"script",ns+"foreignObject") for x in e.iter()), f"{p}: script/foreignObject")
    except Exception as e: errors.append(f"{p}: {e}")
for p in owned_files("*.md"):
    txt=p.read_text(encoding="utf-8")
    for href in re.findall(r"\]\(([^)]+)\)",txt):
        if href.startswith(("http://","https://","mailto:","#")): continue
        target=href.split("#",1)[0]
        if target: check((p.parent/target).exists(),f"{p.relative_to(root)}: broken {href}")
def check_findings():
    register = (root / "FINDINGS.md").read_text(encoding="utf-8")
    identifiers = set()
    for number, line in enumerate(register.splitlines(), 1):
        if not line.startswith("|") or line.startswith(("| ID |", "|---")):
            continue
        location = f"FINDINGS.md line {number}"
        cells = [cell.strip() for cell in line.strip("|").split("|")]
        if len(cells) != 4 or not all(cells):
            errors.append(f"{location}: expected ID, evidence, finding and source")
            continue
        identifier, _, _, source = cells
        check(bool(re.fullmatch(r"F[0-9]{3,}", identifier)), f"{location}: invalid ID")
        check(identifier not in identifiers, f"{location}: duplicate {identifier}")
        identifiers.add(identifier)
        links = re.findall(r"\]\(([^)]+)\)", source)
        local = [link for link in links if "://" not in link and not link.startswith("#")
                 and (root / link.split("#", 1)[0]).resolve().is_relative_to(root)
                 and (root / link.split("#", 1)[0]).is_file()]
        check(bool(local),
              f"{location}: link to a local report or archived run")
        for link in local:
            path, _, anchor = link.partition("#")
            report = root / path
            if anchor and path.endswith(".md") and report.is_file():
                headings = re.findall(r"^#+ (.+)$", report.read_text(encoding="utf-8"), re.M)
                slugs = {re.sub(r"[^\w -]", "", h.lower()).replace(" ", "-") for h in headings}
                check(anchor in slugs, f"{location}: missing section {link}")
    check(bool(identifiers), "FINDINGS.md: empty register")


check_findings()

readme=(root/"README.md").read_text(encoding="utf-8")
check(len(re.findall(r"^## (?:0[1-9]|1[0-4]) — ",readme,re.M))==14,"README headings")
figs=re.findall(r"!\[[^\]]+\]\((assets/[^)]+\.svg)\)",readme)
check(len(figs)==13 and len(set(figs))==13,"README primary figures")
check(len(list(root.glob("assets/*.svg")))==16,"full atlas")
g=load("docs/graph.json")
for nodes in (g["nodes"],g["documentation"]["nodes"]):
    deps={n["id"]:n["requires"]+n.get("optionalInputs",[]) for n in nodes}
    active=set(); done=set()
    def visit(k):
        if k in active: raise ValueError(f"DAG cycle {k}")
        if k in done: return
        if k not in deps: raise ValueError(f"unknown node {k}")
        active.add(k)
        for q in deps[k]: visit(q)
        active.remove(k);done.add(k)
    try:
        for k in deps: visit(k)
    except ValueError as e: errors.append(str(e))
# The decision diagram intentionally has feedback. Only work dependencies form a DAG.
flow=(root/"docs/IMPLEMENTATION-FLOW.md").read_text(encoding="utf-8")
charts=re.findall(r"```mermaid\n(.*?)```",flow,re.S)
check(len(charts)==4,"expected decision, delivery, science and machine flowcharts")
programme=(root/"docs/RESEARCH-PROGRAMME.md").read_text(encoding="utf-8")
work=graphlib.TopologicalSorter()
for prefix, count, chart in zip("ISM",(9,7,10),charts[1:]):
    expected={f"{prefix}{n:02}" for n in range(1,count+1)}
    ids=set(re.findall(r"^ +([ISM]\d{2})\[",chart,re.M))
    check(ids==expected | ({"S04"} if prefix=="M" else set()),f"{prefix} flow nodes")
    table=flow if prefix=="I" else programme
    check(set(re.findall(rf"^\| ({prefix}\d{{2}}) ",table,re.M))==expected,f"{prefix} task rows")
    edges=re.findall(r"([ISM]\d{2})(?:\[.*?\])? (?:-->|-\.->)(?:\|.*?\|)? ([ISM]\d{2})",chart)
    check({n for pair in edges for n in pair}==ids,f"{prefix} disconnected or unknown task")
    for before, after in edges:
        work.add(after,before)
try:
    tuple(work.static_order())
except graphlib.CycleError as e:
    errors.append(f"work dependency cycle {e}")
c=load("examples/cube-scenario.json")
check(c["near_face_center_ly"]==c["center_distance_ly"]-c["side_ly"]/2,"near geometry")
check(c["far_face_center_ly"]==c["center_distance_ly"]+c["side_ly"]/2,"far geometry")
check(c["emission_year"]==dict(near=-999.5,center=-1000,far=-1000.5),"emission epochs")
check(math.isclose(c["transverse_angle_small_angle_arcmin"],math.degrees(.001)*60),"cube angular size")
d=load("examples/decay-scenario.json")
for row in d["rows"]:
    p=100*math.exp(-math.log(2)*d["proper_elapsed_year"]/row["half_life_year"])
    check(math.isclose(p,row["parent_percent"],abs_tol=1e-10),"decay parent")
    check(math.isclose(100-p,row["decayed_percent"],abs_tol=1e-10),"decay daughter difference")
f=load("examples/fingerprint-example.json")
check(f["synthetic"] and f["reference"]["radius_ly"]==500 and f["score"] is None,"fingerprint boundary")
check(set(load("examples/voxel.json")["domains"])==set("GCQPMITKF"),"8D+F")
check(math.isclose(1.22*550e-9/2*180/math.pi*3600,.0692,rel_tol=.01),"Rayleigh angle")
if errors:
    print("\n".join(errors));sys.exit(1)
print("DFID concept checks passed: XML/JSON, findings, relative file links, 14 sections, 13 primary/16 total SVGs, DAG, implementation and research flows, geometry, decay, 8D+F and fingerprint boundary.")
