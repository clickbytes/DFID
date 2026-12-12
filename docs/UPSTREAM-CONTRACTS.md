# Optional research references for the volume pilot

The [dependency map](DEPENDENCIES.md) records ownership. The gitlinks and [reference inventory](references.json) identify the exact readings for this implementation pass. None of these repositories is loaded at runtime. Use `git submodule update --init --depth 1 -- references/NAME` for a selected repository and `python3 tools/check_references.py` to validate the pins and available files. The check never contacts a remote.

| Owner | Reading and boundary | DFID mapping | Status |
|---|---|---|---|
| FRACTALS | `docs/STATE_8D.md` groups typed state information | G maps to grid support, C to emission epochs. The single dimensionless test field leaves the rest unspecified. | Mapping only, no 8D solver |
| MATTER | `README.md` associates quantities with context | Frame, units, missing mask, inferred status and provenance must travel with an exported estimate. | Direct convention, no parser import |
| BABE | `engine/contract.py` separates scenario and versioned plugin | A future adapter must bind an external law ID, state version, declared reads, contribution-only writes, boundary flux and time convention before comparing forecast budgets. | Adapter required, kinematic translation is a fixture |
| TRUTH | `docs/HARDWARE.md` identifies stages of conventional acquisition | Before importing spectra preserve native sampling, PSF, passband, throughput, units and calibration. The four depth bins are an idealized extra tracer. | Adapter required, no sensor capability inferred |
| ASAP | `docs/INFORMATION-DISTORTION.md` compares estimators under changes in observation | Compare the same underlying field with one and four projections at fixed declared noise per measurement. | Direct experimental convention |
| PRISM | `docs/MATHEMATICS.md` discusses identifiable and null directions | A column of N cells with K observed disjoint nonempty slab averages has rank K and nullity N−K. Rearrangements inside a slab provide explicit controls. | Exact linear control, no general inverse solver |
| MOSAIC | `README.md` frames architecture exploration | Keep logical trace, topology, controller and communication costs separate from CPU measurements. | Hypothetical costs, no imported scheduler |
| GERG | `claims/C-0003.md` fixes the SOL-500 support | The 1 ly cube cannot serve as a SOL-500 candidate. | Scope guard |
| NOVA-X | `research/pca/ACTIVE_MEMORY.md` describes local execution | Charge transfer, metadata, coherence and commit in the optional placement study. | Analytical interface only |

MATTER, BABE, MOSAIC, GERG and NOVA-X have a CC0 declaration at the checkout root. FRACTALS, TRUTH, ASAP and PRISM had no root licence file at these revisions. Treat them as reading references. No code, data or claims were imported. Any future adapter requires its own permission, provenance and compatibility review. A root declaration alone does not clear external data.
