# DFID hybrid computing and executable memory
![Compute fabric](../assets/04-compute.svg)

DFID-X is a **heterogeneous** computer, not a quantum replacement for RAM or a required quantum core. The first operational reference would be CPU + CUDA. NOVA-X PCA explicitly describes near-bank microcode, physical/logical granularity, validation and resource costs. Its architect includes a semantic microcode reference and analytical/trace models, not fabricated active-memory hardware. Its P04 selector result is negative. SENSILICA and MOSAIC offer co-design and evaluation, not hardware ready to install.

| Unit | Proposed workload | Fallback |
|---|---|---|
| Sensor FPGA/ASIC | timestamp, bounded buffering, detector correction in a derived stream | CPU software acquisition |
| CPU | schedule, WCS, provenance, likelihood orchestration, calibration, safety | conventional host |
| GPU | native forward projector/adjoint, convolutions, sparse volume, ensemble inference | CPU double reference |
| REL-MEM near-bank | local dirty masks, bounded interpolation stencil, residual accumulation, notification | optimized CPU/GPU incremental processing |
| QPU (optional service) | small experiment in discrete observation selection or reduced-model sampling | exact enumeration, MILP/heuristics, classical sampling |
| Optical quantum link (separate optional system) | preserve/manipulate coherent optical information for distributed interferometry | direct classical optical interferometry |
| Raw store | immutable checksummed observations, calibration versions | replicated archival storage |

## Active-memory logical block
Physical engines share banks; a logical voxel or block has no dedicated physical processor by default. Choose bank size, word width, queue size, engines, logical block size (e.g. sweep 64 B–64 MiB), link bandwidth and thermal limit. A block descriptor stores owner, support, version, dirty fields, program ID, trigger, authorized dependencies and budget. Code is immutable during invocation; a version change happens at a safe epoch. A bank may execute many block contexts. Ordinary DRAM cannot run arbitrary code in bit cells.

Illustrative **pseudocode**, not an existing DFID ISA:
```text
on CALIBRATION_CHANGED(epoch, affected_region):
  READ_LOCAL derived_tile, prior_version
  CMP epoch, prior_version
  if stale:
    LINK_READ authorized_halo
    REDUCE bounded_weighted_residual
    WRITE_LOCAL staged_estimate_and_variance
    NOTIFY authorized_dependents
  END
```
Only derived products may be written. Commit validated output atomically, deterministic reductions, bounded operations/fan-out, version check, backpressure, retries, no dropped exact events, ECC, access isolation. No arbitrary pointers or hidden host calls. Global solves and nonlocal correlations must go to suitable compute; local stencils do not magically solve global inverse problems. Compare with same algorithm on classical hardware before crediting placement; account data copies, halo traffic, descriptors, idle work, queue hotspots, clock, area, power, and error/recovery.

## Data scaling (illustrative, decimal GB)
A 2048×1024 detector frame with 16-bit samples is 4.19 MB (4 MiB). A hypothetical 1e9-pixel mosaic at 16 bits is 2 GB/frame; at 10 fps it is 20 GB/s before overhead, versus ~42 MB/s for that crop. These are engineering stress cases, not actual telescope sensor parameters.
A 2048×1024×512 synthetic spectral grid with float32 values alone is 4 GiB; adding variance doubles it, before masks and covariance. A 256³ physical grid at 128 B header/summary per voxel is 2 GiB; 512³ is 16 GiB. Spectra, sparse composition, ensembles, indexes and temporary buffers are additional. Use SoA, local origins, hot/warm/cold pools, tiled out-of-core processing and selective refinement. Initial desktop design reference: 16 CPU cores, 128 GB RAM, RTX 3070 Ti (8 GB nominal VRAM); benchmark measured device and use tiles to fit working set. Not a real-time throughput promise.

## Two different quantum branches
Q-compute: encode a small candidate task only after classical profiling. Include state preparation, data movement, circuit depth, noise, repeated shots, error mitigation/correction, queueing and decoding. Report solution quality and full end-to-end resources against a strong CPU/GPU baseline at fixed tolerance. No assumed speedup; do not store the full classical volume in qubits or assume qRAM. Abort if loading/measurement overwhelms any gain.
Q-optical: quantum-assisted long-baseline interferometry is a proposed technology involving quantum communication/memory or entanglement resources, optical coupling, clocks and classical links. A QPU for numerical optimization cannot by itself restore coherence destroyed at detection. Optical quantum memory is not REL-MEM. Include efficiency, coherence, entanglement generation rate, baseline and calibration; no FTL signaling.

External context: [ESO IFU](https://www.eso.org/public/teles-instr/technology/ifu/); [JWST IFU](https://jwst-docs.stsci.edu/methods-and-roadmaps/jwst-integral-field-spectroscopy); [Gottesman et al. 2012, quantum repeaters](https://doi.org/10.1103/PhysRevLett.109.070503); [Nider et al., real PIM systems, USENIX ATC 2021](https://www.usenix.org/conference/atc21/presentation/nider). These establish relevant existing technologies or research, not feasibility of DFID-X.

## Decision rule
A wins only on end-to-end time, energy or cost with equal uncertainty/quality and valid provenance. X wins only if a specified quantum task or optical link passes its own feasibility and classical comparison. Otherwise retain C; negative results are acceptable.

## v0.2 workloads and interfaces
Compute is subordinate to the science. Maintain LC historical support and REF/HIST/FORE trajectories with distinct provenance. GPU forward-projects ensemble samples to native observations and evaluates domain evolution and uncertainty; local active-memory updates may maintain dirty flags, residuals and authorized halo changes across epoch versions. Global covariance and nonlocal evolution require appropriate synchronization/solver. Estimate memory for multiple ensembles and time slices before choosing architecture. PRISM/GERG drive expected information benefit of follow-up. No QPU requirement, and optical quantum links remain a separate technology. See [temporal reconstruction](TEMPORAL-RECONSTRUCTION.md) and [fingerprints](FINGERPRINTS.md).
