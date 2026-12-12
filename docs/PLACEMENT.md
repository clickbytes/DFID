# Optional placement accounting for M07 and M08

**Exploratory model only.** Given the same [logical trace](MACHINE.md), how do descriptor size, local admission, communication and scheduling affect the cost attributed to a placement policy? Run all three policies even when the local candidate loses. The CLI always emits `ranking_status` equal to `WITHHELD`. This model neither calibrates hardware nor closes M06, M07, M08 or the concept gates.

## Reproduce from sim

```sh
./verify.sh
python3 tests/placement.py
mkdir -p runs
./dfid machine trace 8 42 > runs/work.json
./dfid machine placement runs/work.json protocols/placement-v1.json > runs/placement.json
sha256sum protocols/placement-v1.json runs/work.json runs/placement.json
```

The [versioned assumptions](../sim/protocols/placement-v1.json) are fictional inputs. Save modified configurations separately, freeze their hashes and retain failed cases. The unit tests cover admission just below and exactly at capacity, a compute-heavy reversal, blocked bank access, a dependency crossing banks, missing eligibility and a cyclic trace.

## Policy and timing rules

1. Preserve tile IDs, releases, operations, reads, writes and prerequisite edges. Select among ready work by earliest readiness followed by ID. Every tile belongs to bank ID modulo bank count. The model provisions one CPU lane, one local lane per bank, a controller and one shared link.
2. **Fixed CPU** dispatches every task to the host. **Fixed local** attempts a local execution and falls back to the CPU on capacity failure. **Adaptive** chooses the eligible target with earliest predicted completion using current reservations. Ties use CPU. The controller serializes dispatch and charges admission on both local-aware policies. Adaptive selection adds its own charge even on rejection.
3. Round the sum of input and output bytes up to whole logical blocks. Local working space includes one descriptor per block. Compare that request with the bank working budget. This is per-operation scratch space, excluding the persistent dataset, code and ECC. A rejected request consumes one descriptor lookup and one extra control message, then pays the full CPU execution cost. A feasible local option declined by the selector is recorded separately as `cpu-preferred`.
4. A CPU execution transfers uncached reads and all writes. Local reads charge full bank traffic. The model stages every remote predecessor output once per dependency, with source and destination memory charges. Each incoming dependency adds a notification. A cross-bank edge adds a payload message. This conservative staging assumption may overcount control-only edges. It does not infer a production data layout.
5. Every tile pays coherence traffic per accessed block, dispatch and acknowledgement messages, commit bytes and commit delay. Successful local placement also pays metadata traffic at the bank. Per-message latency and the rounded aggregate link time are reserved together at the start of service. The bank remains reserved through memory access, compute and commit. Source banks stay occupied during remote staging through the memory phase. The CPU lane stays busy during a host operation. Children see results only after commit.
6. Each run exposes the full policy decision ledger, totals and rejected cases. Link bytes include payload, interbank staging, coherence, control and commit traffic. Metadata bytes charge bank service separately. Times use integer virtual nanoseconds. The link reservation prepays all traffic including eventual acknowledgements. This analytical list scheduler omits packet-level causality and bounded queue stalls. Do not mix its durations with the M02–M05 discrete-event model.

## Controls and interpretation

The one-tile test uses two input bytes, one output byte and five additions. The baseline protocol rounds its payload to 256 bytes plus 32 bytes of metadata. A 287-byte budget forces fallback. A 288-byte budget admits it. The fixed CPU sends 35 bytes and the admitted local option still sends 32 bytes. With 5000 operations and the same payload the adaptive policy selects CPU and pays the decision cost. These checks exercise accounting and policy sensitivity. There is no numerical solver or real near-memory execution in this command.

The optional [NOVA-X active memory proposal](https://github.com/clickbytes/NOVA-X/blob/f2c50b3fffe6aeeb2ae7e6bfbdfccd20eefacfac/research/pca/ACTIVE_MEMORY.md) motivates distinguishing logical block size from physical engine count, charging descriptor storage and retaining fallback. This adapter does not implement its microcode or validate its hypotheses. The MOSAIC-related assumption here is a generic scheduling question about fixed versus adaptive placement. The earliest-finish heuristic belongs to DFID. No MOSAIC implementation, topology, measured rate or result is imported.

Before a hardware comparison, establish an output oracle, matched optimized incremental CPU and available GPU baselines, cache and link measurements, memory capacity including persistent state, guard and retry costs, queue limits, and calibrated uncertainty. Keep policy timing separate from evidence about numerical accuracy.
