# Portfolio map — use knowledge, do not duplicate it
![Portfolio](../assets/05-portfolio.svg)

Reviewed the accessible Clickbytes repository inventory (67 entries at the time of this concept pass, including unrelated and empty repositories) and selected relevant README/contract files, not all code or claims. Count is an inventory snapshot, not an exhaustive audit. That initial pass used direct references only. The simulator now records [nine optional pinned checkouts](UPSTREAM-CONTRACTS.md). No upstream code has been copied or modified. The branch links below are living sources. Relevant inspected blob SHAs are recorded where available (blob IDs, not commit pins). A future executable integration must pin commits, audit licenses and verify interfaces and claim status.

| Ownership | Role in DFID | Read / evidence boundary |
|---|---|---|
| [TRUTH](https://github.com/clickbytes/TRUTH) | optical/material calibration and D01–D14 | [hardware](https://github.com/clickbytes/TRUTH/blob/main/docs/HARDWARE.md) blob 9ee6f76a757f479fcad321a2ffc2c78ef54ecf9d; [master](https://github.com/clickbytes/TRUTH/blob/main/docs/MASTER-RESEARCH.md) e30f022456e237c232dae65e1f6e465be8d71556; no validated custom instrument |
| [ASAP](https://github.com/clickbytes/ASAP) | observational selection, pipeline/mixing distortion | [definition](https://github.com/clickbytes/ASAP/blob/main/docs/INFORMATION-DISTORTION.md) a6ee80d418c562a1a803d1198e90363675c57164 |
| [ASAP-SPACE-FINGERPRINTS](https://github.com/clickbytes/ASAP-SPACE-FINGERPRINTS) | visual precedent, crop and calibration UI | [README](https://github.com/clickbytes/ASAP-SPACE-FINGERPRINTS/blob/main/README.md) synthetic observatory, not hardware |
| [GERG](https://github.com/clickbytes/GERG) | Window, complementary tracers, M31 depth/field similarity | [programme](https://github.com/clickbytes/GERG/blob/main/docs/PROGRAMME-WINDOW.md) 43b2236e9ff7b04f94961df7f78c72520e92f42a; no life claim |
| [FRACTALS](https://github.com/clickbytes/FRACTALS) | canonical starting 8D+F contract and adaptive hierarchy | [state](https://github.com/clickbytes/FRACTALS/blob/main/docs/STATE_8D.md) 8f9675b4716c6289066ea1f0cdb034146aec98b7; bootstrap specification, not a validated universal solver |
| [BABE](https://github.com/clickbytes/BABE) | population evolution, hot/cold data | [state.py](https://github.com/clickbytes/BABE/blob/main/engine/state.py) 5a72d562501bf0fe7c27f594f6c015029ed829c8; not all domain plugins implemented |
| [MATTER](https://github.com/clickbytes/MATTER) | context, relational evidence, missing states | [README](https://github.com/clickbytes/MATTER/blob/main/README.md) 8f985df60b720518b39b9e47a9618c730922671f; heavy arrays stay external |
| [NICEIL](https://github.com/clickbytes/NICEIL) | nuclear state/mass and separation models | [README](https://github.com/clickbytes/NICEIL/blob/main/README.md) e226ace283f816a6f16310d5b22799bc00383386; no automatic isotope recovery |
| [PRISM](https://github.com/clickbytes/PRISM) | identifiability and measurement selection | [math](https://github.com/clickbytes/PRISM/blob/main/docs/MATHEMATICS.md) a975f7de50422a6466a25e9b48373bd827bd79ea; research method, no discovery claimed |
| [NOVA](https://github.com/clickbytes/NOVA) | stable REL semantics | [README](https://github.com/clickbytes/NOVA/blob/main/README.md) 810ed6e894bbffde71e3a50362746d96f4b41383; bounded conformance, not universal advantage |
| [NOVA-X](https://github.com/clickbytes/NOVA-X) | RESOLVE, active-memory PCA, microcode candidate | [PCA](https://github.com/clickbytes/NOVA-X/blob/main/research/pca/README.md) 4f83fd53f90748843ab9af3a77f076855225cbc0; [microcode](https://github.com/clickbytes/NOVA-X/blob/main/research/pca/ACTIVE_MEMORY.md); architect reference/analytical models, no fabricated memory |
| [MOSAIC](https://github.com/clickbytes/MOSAIC) | architecture Pareto comparisons | [README](https://github.com/clickbytes/MOSAIC/blob/main/README.md) b975bcc074684498209641e8728eea6ff77227db |
| [SENSILICA](https://github.com/clickbytes/SENSILICA) | event processing and sensor co-design | [README](https://github.com/clickbytes/SENSILICA/blob/main/README.md) 6f1e035638934f7afa71c6c34d8e99b935a4b091 |
| [SEED-G](https://github.com/clickbytes/SEED-G) | equation/units/dependency graph | [README](https://github.com/clickbytes/SEED-G/blob/main/README.md) 928318328f0a762ab8c05fe0742b2d686caa7276; no universal generator established |
| [time-matters](https://github.com/clickbytes/time-matters) | conditional clock models, exact exclusions | [README](https://github.com/clickbytes/time-matters/blob/main/README.md) b053d96e18b4babd931d7600dce0eff833bd1b41; not a substitute for relativity |
| [SEED](https://github.com/clickbytes/SEED), [AVED](https://github.com/clickbytes/AVED), [Objectivity](https://github.com/clickbytes/SPECIAL-THEORY-OF-OBJECTIVITY) | optional hypotheses and standard-physics comparisons through the upstream graph | conditional, no baseline dependencies or new evidence adopted |
| [LINKZ](https://github.com/clickbytes/LINKZ) | conceptual coordination and evidence exchange | [README](https://github.com/clickbytes/LINKZ/blob/main/README.md) 89a9df4c7348471d8148506a7299d115cb2ec081; not a required runtime |

Central portfolio [index](https://github.com/clickbytes/clickbytes), [cross-programme audit](https://github.com/clickbytes/clickbytes/blob/main/physics/RESEARCH-AUDIT-2026-12-11.md) and [master graph](https://github.com/clickbytes/clickbytes/blob/main/physics/MASTER_GRAPH_PLAN.md) provide coordination context. The audit explicitly does not establish a solution to a major open physics problem. Conditional inputs such as half-life-3, fate-of-carbon, mass-confusion, dessert, quasars and life-related models belong under their existing owners/ASAP/FRACTALS graph; no need to directly depend on every sibling. No public TRUTH-X separate repository was located in the accessible inventory; DFID-X is a proposed variant here, not a claim of importing an existing implementation.

### Ownership rule
DFID owns architecture diagrams, interface mappings, reference design scenarios, limitations and presentation. A new measurement method belongs to TRUTH/ASAP/GERG/PRISM, state solver to BABE/FRACTALS, physical representation to MATTER, compute to NOVA-X/MOSAIC/SENSILICA. Propose upstream work separately; don't silently modify or fork. A source change must not upgrade the evidence class without review.

## v0.2 clarification
GERG's primary mission is inherited as a reference: its [Window programme](https://github.com/clickbytes/GERG/blob/main/docs/PROGRAMME-WINDOW.md) and [C-0003](https://github.com/clickbytes/GERG/blob/main/claims/C-0003.md) identify SOL-500 as a sphere of radius 500 ly. A 1 ly cube is a separate illustrative support. Rechecked FRACTALS state, TRUTH register, ASAP distortion, PRISM mathematics, NOVA-X PCA/Architect, BABE state and MATTER context during this revision; their previous recorded blob IDs still match (apart from files not rechecked). This historical review predates the optional checkouts below. The FTL aspiration in historical TRUTH records is outside DFID's mission; leave upstream unchanged. Context only: [half-life-3](https://github.com/clickbytes/half-life-3), [fate-of-carbon](https://github.com/clickbytes/fate-of-carbon), [recurrent-abiogenesis](https://github.com/clickbytes/recurrent-abiogenesis) require separate interface audit before quantitative use. No inference of life. [References](REFERENCES.md) distinguishes established context and proposed integration.

## Optional research checkouts

From the DFID root, fetch only the references needed for the task.

```sh
git submodule update --init --depth 1 -- references/GERG references/NOVA-X
git submodule status
```

| Path | Pinned commit | Read first | DFID question |
|---|---|---|---|
| `references/GERG` | [fb958865](https://github.com/clickbytes/GERG/tree/fb958865da5adeff6cd497fa44f8e31014bd3939) | `FINDINGS.md`, `docs/PROGRAMME-WINDOW.md`, `claims/C-0003.md` | S04 and S06 depth ambiguity, comparable support and SOL-500 constraints |
| `references/NOVA-X` | [f2c50b3f](https://github.com/clickbytes/NOVA-X/tree/f2c50b3fffe6aeeb2ae7e6bfbdfccd20eefacfac) | `research/pca/README.md`, `research/pca/ACTIVE_MEMORY.md`, `research/pca/architect/README.md` | M05 and M07 operation accounting, locality and negative controls |

Both checkout roots declare CC0 1.0. Review asset-specific provenance before any import. Use these as read-only context. The gitlinks pin the source revisions. Do not follow remote HEAD automatically. Review changes in evidence, licenses and interfaces before updating a pin. No upstream executable, data or nested submodule is required by the CLI or tests.

The [volume pilot catalogue](UPSTREAM-CONTRACTS.md) covers the additional optional gitlinks, exact readings and adapter boundaries.
