# DFID.Sim 0.1 — synthetic console laboratory

Read [AGENTS.md](AGENTS.md) to continue development and the [research programme](../docs/RESEARCH-PROGRAMME.md) for experimental decisions. This module is part of the [DFID checkout](../README.md). It shares the parent examples and research documents.

## Reproduce the pilot on Linux

Install a .NET 10 SDK, Python 3 and GNU core utilities. No external NuGet or Python packages, network data, GPU or sibling checkout are needed. Run from the sim directory.

```sh
chmod +x dfid verify.sh experiment.sh
./verify.sh
./experiment.sh runs/first
(cd runs/first && sha256sum -c SHA256SUMS)
cat runs/first/image-near/estimate.json
cat runs/first/probe-near/estimate.json
cat runs/first/cpu-des.json
```

Choose a fresh run directory each time. The scripts use the Release build. CLI errors go to stderr with exit 2 for invalid arguments or data and 1 for execution errors. A successful scientific abstention exits 0.

## Individual operations

```sh
./dfid geometry --scenario ../examples/cube-scenario.json --format json
./dfid observe 64 42 far image runs/sample
./dfid reconstruct runs/sample/observation.json > runs/sample/estimate.json
./dfid evaluate runs/sample/truth.json runs/sample/estimate.json
./dfid replay runs/sample/trace.json machines/cpu.json serial
./dfid replay runs/sample/trace.json machines/cpu.json des
```

The geometry operation uses the assumed cube distance and flat static frame. It computes a one-year light travel spread independently of the expected answers. The projection pilot is a separate dimensionless control. It does not evolve a cube over 1000 years.

Observe accepts side 2–256, a signed 32-bit seed, near or far, image or probe, and a new directory. A seeded integer texture fills only the first or last plane of a cubic array. Full depth sums are identical for the paired cases. Probe adds the exact brightness sum of the first plane. Only the two plane hypotheses are allowed. A zero probe is a known value, a null probe is missing. Do not extrapolate this decision rule to noisy observations.

The observer writes truth, observation, trace and manifest as separate JSON artifacts. Reconstruction reads only the observation. Evaluation returns null correctness for an abstention. The pilot script is a public regression demonstration. For a blinded study isolate the evaluator and use opaque sample identifiers.

## Reading the machine output

One tile is one image row. Each of N tiles reads 4N² logical bytes, adds N² integers and writes 4N logical bytes. The trace excludes the probe, input generation, caching, instrumentation, index arithmetic and I/O. It describes algorithmic demand. The CPU implementation runs a sequential loop.

Each transfer costs latency plus ceil(bytes / bytes_per_ns). Each compute batch costs launch plus ceil(operations / ops_per_ns) on one lane. All costs use integer nanoseconds. Serial sums every service time. DES schedules all reads at time zero on one shared half-duplex link. Each read enables compute on the earliest free lane, which enables a write on that link. Equal arrivals follow insertion order. Buffers are unbounded. Queue time sums waiting across tasks and can exceed elapsed time. The input limit is 100000 tiles and 1024 lanes. Overflow rejects the run.

For side 64 and seed 42 the control results are UNKNOWN twice without a probe and two correct inferences with a probe. These are four deterministic checks. The supplied profiles yield the following virtual costs.

| Profile | Serial ns | DES ns |
|---|---:|---:|
| cpu | 109696 | 43520 |
| gpu | 413184 | 92160 |
| local | 162432 | 29440 |

All rates are invented scenario parameters. Each profile uses the same abstract resources. These numbers convey no measured hardware performance or advantage. No CUDA, bank-level memory, quantum processor, physical sensor or validated evolution solver is implemented.
