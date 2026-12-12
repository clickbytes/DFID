# Concept graph and decision gates

See the [implementation and research flow](IMPLEMENTATION-FLOW.md) for the executable simulator, parallel tasks and evidence decisions.

This is a presentation roadmap, not a research-progress percentage or a commitment to manufacture hardware. P00–P02 define the initial concept. Other gates are optional and have not been executed. Keep work within DFID unless an upstream owner accepts a separate task.

```mermaid
flowchart TD
 P00[Scope + repository ownership] --> P01[Native observation contract]
 P00 --> P02[8D+F voxel mapping]
 P01 --> P03[Classical archive replay concept]
 P02 --> P03
 P01 --> P04[Optical design and calibration budget]
 P03 --> P05[Identifiability and held-out control]
 P04 --> P05
 P05 --> P06[CPU GPU performance baseline]
 P06 --> P07[Active memory placement comparison]
 P06 --> P08[Small QPU task comparison]
 P04 --> P09[Optional quantum optical feasibility]
 P05 --> P10[Visualization and provenance]
 P07 --> P11[Integrate accepted options]
 P08 -. optional .-> P11
 P09 -. optional .-> P11
 P10 --> P11
```

| Gate | Owner / dependency | Deliverable and exit rule |
|---|---|---|
| P00 | DFID / central index | proposal and explicit scope; current document |
| P01 | TRUTH, ASAP | documented native observation fields, distortion mapping; current design only |
| P02 | FRACTALS, MATTER, BABE | typed 8D+F mapping plus synthetic sample; current design only |
| P03 | TRUTH, GERG | optional archival NGC 628 replay using upstream tools; separate raw/derived, no fabricated measurements |
| P04 | TRUTH-H | optical configuration tradeoffs, photon/thermal/sampling budgets, calibration references |
| P05 | PRISM, GERG, ASAP | simulated degeneracy controls, independent tracer, held-out errors/coverage and failure cases |
| P06 | NOVA-X, existing CPU/CUDA | reproducible timings, peak memory, same quality, end-to-end costs |
| P07 | NOVA-X PCA, MOSAIC | microcode oracle, locality vs communication; pass only if resource advantage or useful bounded negative result |
| P08 | quantum external | encode one small optimization or sampling task; compare classical baseline; optional fail/skip |
| P09 | quantum optics external | optical transfer/coherence/clock/link budget; optional fail/skip |
| P10 | DFID | show observed vs inferred vs unknown and timelines, accessible graphics, citations |
| P11 | DFID | presentation update with only accepted features; physical construction needs separate design |

No gate asserts FTL communication, true 8-dimensional spacetime, or exact voxel recovery. Future work uses upstream-owned evidence; no code or experiment work is mandatory for this concept repository. See [machine-readable plan](graph.json).

## v0.2 documentation DAG (separate from P00–P11)
D0 scope → D1 upstream contracts → D2 geometry and D3 state contract → D4 temporal model → D5 fingerprint and D6 atmosphere → D7 hardware mapping → D8 figures → D9 README/docs → D10 checks → D11 publication. See [graph.json](graph.json). These are documentation tasks only. Optional P gates remain unexecuted except documented design contracts; no archival replay, remote prediction or hardware validation performed by publication. D10 structural/numeric checks are distinct from visual review and physical validation. Future optional research: known-truth synthetic case → archive replay → suitable epoch-holdout hindcast → persistence vs physics → identifiability and uncertainty → CPU/GPU baseline → optional near-memory / QPU comparisons. A remote present after 1000 years cannot be directly verified now.

See the [proposed console simulator design](SIMULATOR-PLAN.md) for software boundaries and acceptance tests.

The [research programme](RESEARCH-PROGRAMME.md) separates scientific controls, machine calibration and handoff criteria.
