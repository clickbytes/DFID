# DFID.Sim bounded machine replay

I03 and I05 add a deterministic virtual schedule for M02–M05. This is a cost model. The two profiles below use invented rates. Neither is calibrated, and no accelerator has been executed. Keep the [legacy replay](../sim/README.md) for pilot regression.

## Run from the sim directory

```sh
./verify.sh
python3 tests/machine.py
mkdir -p runs
./dfid machine trace 8 42 > runs/projection-v2.json
./dfid machine replay runs/projection-v2.json machines/bounded-cpu.json
./dfid machine replay runs/projection-v2.json machines/bounded-offload.json
```

The trace command runs a seeded, static near sheet without a depth probe. An independent counted implementation compares every image pixel, the integer reduction and the UNKNOWN result against the CPU reference. It checks the projection workload against the scalar counts and fails on disagreement. Instrumentation stays outside timed production kernels.

Each of N projection rows adds N² integers, reading 4N² bytes and writing 4N bytes. One reconstruction task waits for all rows, reads the complete 4N² byte image and adds N² integers to produce a four-byte sum. Input generation, validation, metadata, indexing, I/O and data placement overhead are excluded. This trace counts the two arithmetic kernels only. A replay schedules the same work without computing or checking a new image. A real device backend would still need independent output agreement tests.

## Contract and scheduling

A minimal two-tile trace follows. Tile IDs are unique nonnegative integers. Each list of prerequisites must be unique and acyclic. Array order resolves simultaneous independent arrivals.

```json
{
  "schema": "dfid-trace/2",
  "tiles": [
    {"id": 0, "read_bytes": 2, "operations": 5, "write_bytes": 1, "depends_on": []},
    {"id": 1, "read_bytes": 2, "operations": 5, "write_bytes": 1, "depends_on": []}
  ]
}
```

- A tile becomes ready once all parents complete and its optional nonnegative release_ns is reached (default 0). Tied events run in insertion order. Cycles, missing dependencies and stalled execution are rejected.
- The ready list represents external demand. Admission reserves one read slot through transfer, memory read and waiting for compute. A full input buffer stalls admission. This schedule retains pending requests. Frame dropping requires a separate upstream acquisition policy.
- Each bank is an independent half-duplex FIFO server. The bank index is tile ID modulo the bank count. Device bandwidth applies per bank. Each nonempty transfer takes latency plus the ceiling of bytes divided by rate. Optional cached_read_bytes (default 0) assumes a zero-time local hit for that part of the read. It does not change logical counts or host transfers. This tests cache sensitivity without predicting cache state.
- Launch requires a free compute lane and a reserved write slot. The oldest fully loaded task uses the lowest free lane. Its lane is busy for launch plus the ceiling of operations divided by operations per nanosecond. Launch overhead is included once. Compute frees the lane, then submits a bank write. A write slot remains occupied through output delivery. Reserving it before compute propagates downstream pressure to the read buffer.
- Positive link_bytes_per_ns adds a separate FIFO half-duplex host link with link_latency_ns per transfer. Streamed work uploads the full input before a bank read. Setting resident to true assumes inputs already available on the device and excludes preload from the interval. Both cases return all results, including intermediate rows. Dependencies include those downloads. Compare resident and streamed intervals only with this difference disclosed.
- Read and write capacities count tiles, each 1–100000. Banks and lanes each range from 1 to 1024. The maximum is 100000 tiles and one million dependency edges. Invalid inputs and 64-bit overflow exit with code 2.

See the [CPU profile](../sim/machines/bounded-cpu.json) and [offload profile](../sim/machines/bounded-offload.json). For both, elapsed_ns spans time zero through the last delivery. Per-tile end_ns minus ready_ns includes admission delays. Subtract release_ns instead to include dependency waits. Buffer peak counts reserved slots. Slot_ns sums occupancy time, blocked_ns sums waiting from readiness to admission for reads and from completed read to dispatch for writes, including compute lane waits. Busy time is reported by lane, bank and transfer link. Totals across tasks can exceed elapsed time. The scheduler checks byte counts, operations and completions against the input trace before returning.

## Regression record, 2026-12-12

Baseline 15816af, SDK 10.0.405, Release on Linux. For the two-tile fixture above with both capacities 1, two lanes, one bank, unit byte and operation rates, and zero launch and latency, the expected schedule is below.

| ID | Input read | Compute | Output write | Wait before admission | Wait after read |
|---|---|---|---|---|---|
| 0 | 0–2 | 2–7 | 7–8 | 0 | 0 |
| 1 | 2–4 | 8–13 | 13–14 | 2 | 4 |

The test reproduces 14 virtual ns. With both capacities raised to 2, two lanes take 10 virtual ns, one lane takes 13, and two independent banks with two lanes take 8. The 8³ diagnostic run above records nine completions, 2304 logical bytes read, 260 bytes written and 576 additions. CPU and streamed profiles yield 923 and 16845 virtual ns respectively. These values exercise the schedule only. Follow the [M06 calibration protocol](RESEARCH-PROGRAMME.md) before predicting physical durations. An observed device transfer, cache policy, acquisition failure model and a real accelerator kernel remain separate investigations.
