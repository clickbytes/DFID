# DFID.Sim integration review, 2026-12-12

The [local report](../sim/evidence/2026-12-12/REPORT.md) records a synthetic feasibility experiment. The [machine-readable decision](../sim/evidence/2026-12-12/decision.json) withholds an architecture ranking. The development pipeline can be run with no Git submodules or network access using the [console instructions](../sim/README.md).

## Evidence trail

| Step | Evidence | Review decision |
|---|---|---|
| I01 | Pilot revision 15816af and legacy fixtures | Six virtual timings and both ambiguous projections reproduced before integration |
| I02–I04 | [Study design](S03.md), [manifest](../sim/evidence/2026-12-12/manifest.json), [summary](../sim/evidence/2026-12-12/summary.json) | Development estimated 152 clusters. Retained 200 held-out clusters at 8a7da39. Recomputed all 14400 trial scores and checked the primary interval independently. |
| I05 | [Recorded trace](../sim/evidence/2026-12-12/trace.json) and [scheduling tests](../sim/tests/machine.py) | CPU image and reduction agree with reference. Logical traffic and counterfactual link traffic stay separate. |
| I06 | [Detector v2](INSTRUMENT.md) and [diagnostics](../sim/evidence/2026-12-12/report.json) | Reject v1 despite its aggregate residual checks. The v2 rerun meets the new mask regression and original thresholds. The projection workload is identical. |
| I07 | [M06 samples](../sim/evidence/2026-12-12/calibration.json) | At 8a7da39 the held-out median errors were 4.21% and 9.72%. The training errors at 16 and 128 were 37.10% and 28.07%. Retain the narrow screening pass and flag likely size sensitivity. |
| I08 | [CPU replay](../sim/evidence/2026-12-12/cpu-stream.json) and [virtual scenarios](../sim/evidence/2026-12-12/sweep.json) | Independent schedule checks reproduced 576 frame records. Only the projection service uses host timing. |
| I09 | [Replay command](../sim/evidence/2026-12-12/command.txt) and [checksums](../sim/evidence/2026-12-12/SHA256SUMS) | Clean replay at 939a375. Later code adds measurement-phase counters and shares atomic output staging. Archived runs retain their original binaries' hashes and measurements. |

The initial scratch replay used 8a7da39 plus in-progress reporting code. The archived report comes from the clean replay identified above. The original S03 held-out likelihood and data generator agree by design. The S04 experiment uses development seeds and tests the response operator separately. It supplies no independent replication of S03.

## Acquisition and reporting contract

After a Release build, run these commands from sim with an unused output path.

```sh
./dfid instrument protocols/s04.json runs/capture
(cd runs/capture && sha256sum --quiet -c SHA256SUMS)
./dfid stream runs/capture/stream.json protocols/m09-v1.json machines/bounded-cpu.json machines/bounded-offload.json
./dfid cpu-stream runs/capture/stream.json protocols/m09-v1.json evidence/2026-12-12/calibration.json
```

The S04 stream contains 32 projections of side 32. One compute server processes frames in arrival order. The per-frame service is either a bounded virtual tile schedule or one fixed service time from the archived sequential CPU kernel. A separate FIFO writer accepts one output image per frame. A slot remains occupied through write completion. Departures at the arrival instant free capacity before admission. Full queues drop new arrivals. Storage time is latency plus the ceiling of output bytes divided by the write rate. No energy model is available.

The [policy file](../sim/protocols/m09-v1.json) fixes four slots. Regular arrivals are separated by 50000 virtual ns. The burst stressor offers four frames at each tick, multiplying load by four. The fault case stalls the first write by 500000 ns. The p95 is the nearest-rank latency among stored frames. Report drops alongside latency. A fault on a dropped frame is recorded as uninjected.

CPU replay recomputes the timing screen from raw samples. The reviewed capture is identified by its exact digest. Other passing files are exploratory. If quality fails, M06 fails or no matching side was measured, CPU replay withholds the result. The p10, median and p90 scenarios repeat a constant service time across frames. Their spread illustrates timing sensitivity and is not a confidence interval. The concurrent sweep includes uncalibrated cases even when controls fail, always withholding a ranking. A standalone stream file is a caller assertion. For reviewed evidence use the complete instrument directory and verify its checksums and settings.

## Next decision

A hardware comparison needs an independent device measurement, equal output quality, transfer accounting and measured storage costs. The [placement policies](PLACEMENT.md) support sensitivity analysis only. The [forecast and ranking fixtures](EVALUATION.md) test evaluators. The [archive decision](ARCHIVE.md) records why the M31 candidate cannot support a scientific transfer claim. No optional P gate has been passed by this integration.
