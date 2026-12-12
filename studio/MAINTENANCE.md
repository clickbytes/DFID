# Maintaining DFID Studio

[User guide](README.md) · [Component and study index](COVERAGE.md) · [Research programme](../docs/RESEARCH-PROGRAMME.md)

## Data flow and ownership

Studio owns the visualization, its relationships to studies and an offline copy of selected metrics. The DFID simulator owns the calculations and archives. Studio uses the local checkout as its input and has no runtime dependency on sibling repositories.

| File | Responsibility |
|---|---|
| [index.html](index.html) and [style.css](style.css) | Workspace layout, inspector, controls, legend, help and responsive presentation |
| [catalog.js](catalog.js) | Assembly names, roles, assumptions, open questions, proposed changes and memory variants |
| [model.js](model.js) | Procedural geometry, component IDs, study keys and exploded offsets. The positive X axis points from the aperture toward the electronics. |
| [viewer.js](viewer.js) | Camera, selection, assembly navigation, research colors, graph, review, coverage, metric formatting and live refresh |
| [studies.json](studies.json) | Explicit mappings to local evidence and code |
| [studio.py](studio.py) | Read-only HTTP routes, metric extraction, source digests, snapshot export and check command |
| [snapshot.js](snapshot.js) | Generated offline records and baseline for the live comparison |
| [check.cjs](check.cjs) | Headless geometry and mapping assertions using the bundled Three.js library |
| [Three.js](vendor/three.min.js) and [license](vendor/three.LICENSE) | Local browser renderer and geometry dependency for the Node check |

## Renderer provenance

The local build is Three.js 0.160.0 (r160). Both files were compared byte for byte with the [published package](https://www.npmjs.com/package/three/v/0.160.0) after checking its archive integrity. The browser and the Node check use the same build. This classic script prints a deprecation warning. An upgrade to the module build must preserve local file access and the headless geometry check.

| Package file | Local file | SHA-256 |
|---|---|---|
| `build/three.min.js` | [Renderer](vendor/three.min.js) | `170c6789f43217c96b3170f4b42fafe135de7f7cd48497a4218f9757ee1d49fa` |
| `LICENSE` | [MIT license](vendor/three.LICENSE) | `852e0e8699169bf9f6fdc6bda3e682d078dcbc738b5d33e74df594721bff271d` |

## What changes automatically

The Python server loads the registry at startup. Its HTTP listener accepts GET requests for the viewer files, explicit document and study paths, and `/evidence.json`. The latter reads the current mapped files on each request. The browser requests it again ten seconds after each attempt. A failed request retains the last loaded data. Reload the page after editing browser assets or replacing the offline snapshot. Restart the server after changing the registry, routes or Python adapters.

Each study record carries the registry fields plus `hashes`, `errors` and `rows`. Each row is a label and a number or Boolean. Some records also carry `passed`, `grids` or `budget`. A digest covers the bytes of a mapped file. For a finding it covers the matching table row in [FINDINGS.md](../FINDINGS.md). The browser compares these digests with its loaded snapshot. The snapshot records the state of the reviewed checkout. Historical runs retain their own source revisions.

| Signal | Meaning and response |
|---|---|
| Changed since snapshot | Inspect each changed source, test, protocol or result. Determine whether the archived run still represents the intended study. Preserve its original scope. |
| Missing file or finding | Check the registry path or stable finding ID. Restore the source or correct the mapping. |
| Archive checksum mismatch | Compare the result with its original archive and adjacent SHA256SUMS. The affected result is withheld from the chart. |
| Missing case or invalid metric | Check schema and field names, units, selection criteria and missing values. Add an adapter for a changed study definition. |
| Archived screen failed | Keep the negative outcome visible and review its report. The Studio integrity check accepts a correctly recorded failed screen. |

Updates follow file changes, including uncommitted edits. Git hooks, test execution, discovery of new studies and regeneration of the offline baseline are outside the refresh loop.

## Change an assembly

1. Give the assembly a stable key in [catalog.js](catalog.js). Supply its name, code, role, current limitation and next design step. Use `variant` of `host` or `local` for alternative memory hardware. Omit it for common parts.
2. In [model.js](model.js), call `part` with the section, assembly key and exploded offset. Start each selectable group with `component`. Geometry created after that call belongs to the group until the next boundary.
3. Choose a stable local key. For example, assembly `detector` plus key `pixels` yields `detector.pixels`. An omitted study key defaults to `design`. Assign a study to a component only when its specific role falls within the documented scope. Parent and child assignments are independent.
4. Update the functional lanes in `drawGraph` when interfaces change. Document missing physical links as proposed functions. Check both memory variants and update the [inventory](COVERAGE.md) when IDs, counts or associations change.

A child inspection uses its own role and study, and displays the parent assembly's limits and next step. The close-up separates components along the instrument axis. Part dimensions, placement and motion illustrate structure. Manufacturing tolerances, mechanical collision checks and optical prescriptions require separate engineering work.

## Map a study

Start with the study protocol and archived evidence. The [registry](studies.json) uses repository-relative paths. The server exposes files through an explicit allowlist. Keep paths within the supported document and simulator directories.

| Field | Contract |
|---|---|
| Registry key | Stable Studio lookup key. Simulator studies use their study ID. The calculation entries use `drift` and `spectral`. |
| `kind`, `title`, `scope` | Evidence class, inspector heading and exact interpretation of the displayed subset. Match the color keys in the viewer. |
| `report` | Markdown document describing the design, calculation or evidence |
| `finding` | Optional stable ID of a related result. Explain any difference between the displayed fixture and the registered finding. |
| `code` | Array of relevant simulator source paths. Providing this field classifies the link as code linked. |
| `test`, `protocol`, `result` | Required with `code`. Point to the check source, study settings or protocol, and archived JSON. |

For a new simulator entry, extend `summarize` in [studio.py](studio.py). Select the intended scene, method, policy and units explicitly. Preserve missing data and rejected cases. Update `read_study` for Boolean rows, recorded decisions or extra fields. Update `showStudy` for new units and chart conventions. Attach the key to its component or graph study button. A source link identifies an implementation. Executed tests and accepted scientific results require their own evidence.

Record material research results alongside their evidence according to [the findings rules](../FINDINGS.md#recording-and-reuse). Use the existing ID for a related result and follow the register's correction procedure. Studio changes alone do not close [scientific gates](../docs/GRAPH-PLAN.md).

## Verify and refresh

Run commands from the repository root. Live serving and snapshot generation use the Python standard library. The Studio check additionally invokes Node.js. The browser and the check use the local Three.js distribution.

```sh
python3 studio/studio.py --check
python3 tools/check_docs.py
```

The [repository workflow](../.github/workflows/simulator.yml) runs the Studio check on pushes and pull requests. The Studio check reads every registry entry, checks the referenced files, validates the selected metrics and compares result digests with adjacent checksum manifests where available. It checks geometry construction, unique IDs, component membership, study keys and at least 50 components in each variant. It compares the regenerated snapshot text with the saved file. The repository documentation check covers local Markdown file targets, JSON, SVG structure, graph dependencies and numerical examples.

If the snapshot differs, review the changed inputs and rerun the relevant study checks under the linked protocol as needed. Once the baseline is ready to update, regenerate and verify it.

```sh
python3 studio/studio.py --snapshot
python3 studio/studio.py --check
python3 tools/check_docs.py
```

The exporter stops on record errors. A successful export replaces [snapshot.js](snapshot.js) through a temporary file. Review the generated diff and include the snapshot with the corresponding registry and documentation changes.

## Browser verification

- Open the local HTML file, then the live URL. Verify the mode label and compare the selected study with its raw record.
- Inspect an assembly, isolate a component, detach it, reassemble and return to the parent. Exercise the same path from **Coverage**.
- Compare all three C3 grids against the selected rows of the [noise summary](../sim/evidence/noise-v1/summary.json). Check signed gains and the scene-specific RMSE separately.
- Switch memory variants. Check the A1 failure and M07 capacity fallback. Follow the science links for S03, C6 and S06.
- Verify that a changed digest raises a review flag and a damaged result is withheld. Use an isolated copy or mocked responses for fault injection.
- Check keyboard navigation, narrow layouts and the rendered Markdown. For LAN use, confirm the viewer and live endpoint from a second device.

## Stage I verification record

On 12 December 2026 the [published viewer](https://github.com/clickbytes/DFID/commit/e9b332aff19be48d2b4ac71483ac7252dba2fd27) passed the [repository checks](https://github.com/clickbytes/DFID/actions/runs/49006877795). The offline snapshot refresh changed two document digests. All metrics and the failed A1 screen were preserved.

- The local HTTP check compared all 67 registered file routes with the checkout and all 11 records at `/evidence.json` with the offline snapshot. A damaged archive in an isolated copy caused the affected chart data to be withheld.
- Chromium with software WebGL displayed the offline file and the loopback server. The review covered both memory variants, component isolation and reassembly, all three C3 grids, the coverage view at 390 pixels, the graph and design review.
- A second device on a LAN was outside this check. The [coverage counts](COVERAGE.md#stage-i-coverage) describe the viewer. They provide no measurement of physical hardware.
