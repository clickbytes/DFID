# Studio component and study index

[Start Studio](README.md) · [Maintain the mappings](MAINTENANCE.md) · [DFID findings](../FINDINGS.md)

## Stage I coverage

The denominator is the number of selectable components in the chosen architecture. It excludes parent assemblies, individual triangles, repeated visual details within a component and science workloads shown only in the graph.

| Memory variant | Assemblies | Components | Code linked | Analysis only | Design only | Distinct simulator studies on parts |
|---|---:|---:|---:|---:|---:|---:|
| Host RAM | 15 | 58 | 8 | 3 | 47 | 4 |
| Near-bank microcode | 17 | 64 | 11 | 3 | 50 | 4 |

**Code linked** counts a connection to an implemented effect, workload or cost model. **Analysis only** points to a documented calculation. **Design only** identifies an illustrative part with an open simulation mapping. A missing file raises a separate record warning. A failed study screen still counts as a link. These counts describe traceability. The [scientific decision gates](../docs/GRAPH-PLAN.md) have their own acceptance criteria.

The choice of memory changes three host components into nine optional components. Six of those nine share a single placement study. This explains the higher link count while the number of distinct studies stays the same.

## Assembly inventory

Each row lists the components in one assembly. The ID in parentheses is the parent key in [catalog.js](catalog.js). Studio uses that key plus a local component key, for example `detector.pixels`. Study tags below identify the linked components. Untagged entries use the design basis. The [geometry builder](model.js) contains the exact IDs, mesh groups and roles.

| Section | Assembly | Components and study links |
|---|---|---|
| Structure | Aperture hood (`hood`) | Hood barrel, absorbing liner, end rings, rim fasteners, baffle stack |
| Structure | Upper shell (`shell`) | Cover panel, stiffening ribs, vent strips |
| Structure | Optical truss (`truss`) | End frames, axial and diagonal braces, mount rail |
| O1 | Secondary mirror (`secondary`) | Secondary cell, reflecting surface, alignment cap, support spider |
| O1 | Primary mirror (`primary`) | Primary cell, concave surface, central collar, retaining hardware |
| O2 | Guide camera (`guide`) | Guide bracket, guide barrel, guide objective |
| O3 | Foreoptics (`relay`) | Relay barrel, relay optic **S04**, lens spacers |
| O4 | Field sampler (`sampler`) | Sampler mount, lenslet array **S04**, edge supports |
| O4 | Disperser (`grating`) | Disperser mount, grating substrate, groove pattern **F013**, plate retainers |
| O5 | Reference lamp (`lamp`) | Source mount, lamp body, reference output **F010**, lamp end cap |
| O6 | Detector array (`detector`) | Detector backplate, sensor carrier, photosensitive tiles **C3**, corner retainers, heat sink |
| O7 | Readout board (`readout`) | Readout PCB, readout controller **S04**, channel packages **F013**, status indicators |
| O8 | CPU module (`cpu`) | Host PCB, processor package **M06**, CPU heat sink, memory sockets, peripheral packages |
| O8 | Rack enclosure (`rack`) | Rack backplane, lower tray, left wall, upper tray, right wall |
| O8 · Host | Memory bank (`ram`) | Modules 1, 2 and 3 **A1** |
| O8 · Optional | Bank carrier (`banks`) | Bank PCB, host contacts **M07**, banks A and B **M07** |
| O8 · Optional | Near-bank engines (`engines`) | Local lanes A and B **M07** |
| O8 · Optional | Microcode controller (`control`) | Control substrate, program sequencer **M07**, control traces |

The instrument follows the [O1–O8 design](../docs/ARCHITECTURE.md). The external station represents a classical CPU/GPU reference, with GPU and device memory shown in the graph. The near-bank layout illustrates one optional architecture. The proposed QPU service and the separate quantum optical link remain outside this assembly. See the [compute contract](../docs/COMPUTE.md).

## Study map

The [study registry](studies.json) lists the current code, test, protocol and archive paths. These links support inspection of the local implementation. Original run provenance belongs to each study archive. The viewer reads archived values without executing the simulator.

| Record | What the viewer shows | Scope and evidence |
|---|---|---|
| S04 | Pass flags for individual effects and combined detector response | Synthetic development controls for blur, sampling, count noise, read noise, missing samples and gain drift. The relay and lenslets point to simplified effects. Optical surfaces and control electronics still need physical models. [Report](../docs/INSTRUMENT.md) · [Data](../sim/evidence/2026-12-12/report.json) |
| C3 · F004 | Sampling grid, mean error and signed gain by noise level | Synthetic detector comparison under a fixed field budget. [Report](../docs/NOISE-RESULTS.md) · [Data](../sim/evidence/noise-v1/summary.json) |
| M06 | Median absolute percentage error at withheld sizes | Sequential projection timing on one CPU host. The screen covers that kernel and runtime. [Report](../docs/M06.md) · [Data](../sim/evidence/2026-12-12/calibration.json) |
| A1 | Pass flags for six combinations of data layout and traversal | The array-of-structures column screen failed. All three illustrated modules refer to the same host experiment. [Report](../docs/MEMORY.md) · [Data](../sim/evidence/memory-a1/capture.json) |
| M07 | Working bytes per tile, bank budget and CPU fallbacks | Analytical placement costs under a fixed local policy. The selector and engine packages illustrate scheduling and resource accounting. Hardware ranking is withheld. [Report](../docs/VOLUME-PLACEMENT.md) · [Data](../sim/evidence/placement-v1/projection.json) |
| F010 · drift | Analysis link on the reference output | The count model tests how differential wavelength shifts affect false alarms. Lamp calibration remains open. [Forecast](../docs/SPECTRAL-PAIR-FORECAST.md) |
| F013 · spectral | Analysis link on the groove pattern and channel packages | The readout analysis varies physical channel count and noise. Groove dimensions, electronics and throughput require separate characterization. [Analysis](../docs/SPECTRAL-READOUT-INFORMATION.md) |

## Read the detector panel

The grid selector reads a single scene from the C3 archive. For `gaussian-cloud`, four slabs and reference noise standard deviation 0.005, the displayed mean root mean square errors round to 0.036995 for 16 × 16, 0.038424 for 32 × 32 and 0.200114 for 64 × 64. The texture illustrates angular sampling density. It carries no calibrated pixel size or measured sky brightness.

The signed chart uses the five structured scenes. Each row gives the mean gain for four slabs, calculated as 16 × 16 RMSE minus 64 × 64 RMSE. A negative value favors the coarser grid for that noise setting. The two displays use different scene populations. [Protocol](../docs/NOISE-PROTOCOL.md) · [Summary](../sim/evidence/noise-v1/summary.json)

## Read the memory panel

In M07 each illustrated bank has a modeled working budget of 65,536 bytes per tile. The four-slab case at side 64 uses 39,168 bytes and returns zero of 64 tiles to the CPU. At side 128 it requires 152,064 bytes and returns all 128 tiles. The bars measure working bytes. The vertical marker is the bank limit. The ratio beside each grid is the fallback count over the total tile count. [Placement results](../docs/VOLUME-PLACEMENT.md)

The budget covers payload blocks and descriptors. Persistent storage, code and error correction require additional accounting. A1 measures host access patterns. M07 models placement and dispatch costs. Executing near-bank microcode on hardware remains a proposed experiment. [Placement rules](../docs/PLACEMENT.md)

## Follow the science graph

The instrument preserves native counts (**RAW**) and produces calibrated measurements (**OBS**). Complementary constraints support inference at emission epochs (**LC**). Candidate earlier histories (**HIST**), a model-evolved reference slice (**REF**) and later forecasts (**FORE**) carry distinct time semantics. Fingerprints (**FP**) compare features on compatible supports and epochs. An unknown field remains distinct from a measured zero. [Time contract](../docs/TEMPORAL-RECONSTRUCTION.md) · [Fingerprint contract](../docs/FINGERPRINTS.md)

The graph links three independent synthetic studies. Their fixtures exercise different questions along the proposed path.

| Study | Inspector metric | Interpretation |
|---|---|---|
| S03 | Mean Brier score at the primary noise setting | Compares image alone, a noisy foreground probe and a shuffled control on ambiguous sheets. Lower is better. [Study](../docs/S03.md) · [Data](../sim/evidence/2026-12-12/summary.json) |
| C6 · F006 | Complete-model interval coverage by elapsed year | The viewer plots the complete arm. F006 records undercoverage when evolution variance was omitted. The tracer uses specified synthetic dynamics. [Study](../docs/EPOCH-UNCERTAINTY-RESULTS.md) · [Data](../sim/evidence/epoch-uncertainty-v1/summary.json) |
| S06 · F007 | Squared distances in the base OBS ranking fixture | F007 describes a separate covariance sensitivity control. Changing shared covariance can change the ranking, and singular covariance can leave the result unknown. [Study](../docs/FINGERPRINT-EVIDENCE-PLAN.md) · [Data](../sim/evidence/2026-12-12/rank.json) |

The fictional one-light-year cube at 1,000 light-years illustrates geometry. The separate SOL-500 reference has a radius of 500 light-years. Studio reads DFID records only. The comparison workflow requires compatible features and support before any ranking.
