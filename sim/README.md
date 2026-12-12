# DFID.Sim — synthetic console laboratory

Read [AGENTS.md](AGENTS.md) to continue development and the [research programme](../docs/RESEARCH-PROGRAMME.md) for experimental decisions. This module is part of the [DFID checkout](../README.md). It shares the parent examples and research documents.

## Quick start for 0.4.0-preview.2
See the [C1–C8 results](../docs/V04-RESULTS.md) for all pilot commands and audits.

The [C3 noise pilot](../docs/NOISE-RESULTS.md) runs with a fixed field budget. The [resolution pilot](../docs/SPRINT-V04.md) runs C1 and C2 together. The stable 0.3.0 binary predates this command.

Use Linux with .NET 10 SDK. Run from the checkout root. The optional Git checkouts are unnecessary. Output directories must be new.

```sh
(cd sim && dotnet build -c Release)
./sim/dfid --version
./sim/dfid experiment resolution --output sim/runs/resolution
cat sim/runs/resolution/validation.json
./sim/dfid experiment compare --universe gaussian-cloud --grid 256 --distance 1000ly \
  --budget 1 --setup 0.05 --read-fraction 0.25 --bank-bytes 65536 --seed 42 --output sim/runs/example
cat sim/runs/example/REPORT.md
(cd sim/runs/example && sha256sum --quiet -c SHA256SUMS)
```

If this checkout has an SDK in sim/.dotnet, `./sim/verify.sh` selects it and builds the simulator before running the tests. The full tests use Python 3.10+ and GNU command-line tools. For [the B1–B9 results and execution flow](../docs/SPRINT-V03.md), run `./sim/depth.sh runs/repeat-03` after verification. Both scripts resolve output paths from sim.

| Operation after `./sim/dfid experiment` | Purpose |
|---|---|
| `compare --universe all --grid 256 --output sim/runs/all` | One compact report for six scenes, two geometries, two estimators and virtual placement |
| `planes sim/runs/all/config.json sim/runs/replay` | Repeat only the scientific calculation |
| `allocation 0.05 0.05 0.25 1` | Inspect independent Gaussian noise versus setup and observation budget |
| `sparse sim/runs/demo/observations.json` | Apply the experimental prior to a dense run's blind input |
| `tiling sim/protocols/placement-v1.json` | Sweep synthetic bank capacities and projection widths |
| `--help` | Display remaining commands and supported scenes |

The compact path supports 16³ through 256³ and complete measurements. Each geometry needs reading SD in [0.025, 0.25]. The budget and the bank size affect different calculations. Interpretation depends on the cost model. The sparse candidate reduced some voxel errors and failed the interval coverage screen. The dense path below retains raw arrays through 128³ and supports missing readings.

## Dense 3D experiments

Use Linux, .NET 10 SDK, Python 3.10+ and GNU command-line tools. Run from the repository root with fresh output paths.

```sh
./sim/verify.sh
./sim/dfid experiment --help
./sim/dfid experiment run --universe gaussian-cloud --grid 64 --distance 1000ly \
  --noise 0.05 --machine cpu-reference --repetitions 10 --seed 42 --output sim/runs/demo
cat sim/runs/demo/REPORT.md
./sim/volume.sh runs/replication
```

Read [the study and decision](../docs/SPRINT-V02.md) before interpreting the profiles. The CLI saves ground truth for evaluation. Pass only observations.json to `experiment infer`. In uncertainty.json the rank and nullity arrays use row-major (y,x) ray order. Intervals use (slab,y,x) order. Null readings contribute no constraints. The report gives posterior coverage as a fraction.

## Integrated study

From the repository root on Linux with .NET 10 SDK, Python 3, gzip and GNU core utilities, choose fresh directories.

```sh
python3 tools/check_docs.py
./sim/verify.sh
./sim/research.sh replay runs/review
(cd sim/runs/review && sha256sum --quiet -c SHA256SUMS)
cat sim/runs/review/REPORT.md
./sim/research.sh development runs/development
```

Replay verifies the stored S03 trial and summary digests. Development generates S03 training data only. Both modes rebuild the CLI, run S04 v2, S05 and S06 examples, audit S07, execute M01–M05 and M07–M10, and reuse the reviewed M06 host measurements. Review REPORT.md, decision.json, source.sha256, worktree.txt and individual JSON outputs. The science split and timing source are recorded separately. If the run is outside Git, the revision is identified as a source archive.

| Work | Implementation and evidence |
|---|---|
| I01–I04 | [Versioned inference, scoring and synthetic holdout](../docs/S03.md) |
| I05 | [Queues, dependencies, banks, cache and transfer assumptions](../docs/MACHINE.md) |
| I06 | [Detector controls and rejected v1 masks](../docs/INSTRUMENT.md) |
| I07 | [CPU calibration](../docs/M06.md) and [exploratory placement](../docs/PLACEMENT.md) |
| I08–I09 | [Acquisition and evidence review](../docs/INTEGRATION.md) and [local report](evidence/2026-12-12/REPORT.md) |
| S05–S07 | [Forecast and feature evaluation](../docs/EVALUATION.md) and [archive review](../docs/ARCHIVE.md) |

Use `./sim/dfid --help` for individual commands after building. Test inputs, controller profiles and evidence use explicit units and versioned protocols. Git submodules are optional.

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

## Build the standalone Linux x64 package

Run `./sim/publish-linux.sh runs/DFID` from the checkout root on Linux x64. This requires the SDK, Python and GNU command-line tools. The first restore may need network access for the runtime pack. The target must be new. The package includes runtime notices and [operating instructions](DISTRIBUTION.md). The published CLI runs independently of the SDK and the study archives.
