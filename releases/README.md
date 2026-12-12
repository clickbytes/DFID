# DFID.Sim releases

The Git history holds source, experiment protocols, [reviewed evidence](../docs/SPRINT-V03.md), example results and release checksums. Download packaged files from this repository's [GitHub Releases](https://github.com/clickbytes/DFID/releases). Simulator tags are separate from the DFID concept version.

| Simulator | Source revision | Files | Integrity |
|---|---|---|---|
| [0.4.0-preview.2](https://github.com/clickbytes/DFID/releases/tag/sim-v0.4.0-preview.2) | e577606 | [C1–C8 results](../docs/V04-RESULTS.md), [Linux x64 preview](https://github.com/clickbytes/DFID/releases/download/sim-v0.4.0-preview.2/DFID-0.4.0-preview.2-linux-x64.tar.gz), source and evidence | [SHA256SUMS](0.4.0-preview.2/SHA256SUMS) |
| [0.4.0-preview.1](https://github.com/clickbytes/DFID/releases/tag/sim-v0.4.0-preview.1) | 79bbcb1 | [C1 and C2 results](../docs/SPRINT-V04.md), [Linux x64 preview](https://github.com/clickbytes/DFID/releases/download/sim-v0.4.0-preview.1/DFID-0.4.0-preview.1-linux-x64.tar.gz), source and evidence | [SHA256SUMS](0.4.0-preview.1/SHA256SUMS) |
| [0.3.0](https://github.com/clickbytes/DFID/releases/tag/sim-v0.3.0) | 62e613b | [Linux x64](https://github.com/clickbytes/DFID/releases/download/sim-v0.3.0/DFID-0.3.0-linux-x64.tar.gz), [Research report (PDF)](https://github.com/clickbytes/DFID/releases/download/sim-v0.3.0/DFID-0.3.0-report.pdf), [six-scene example](0.3.0/results/REPORT.md), [verification notes](0.3.0/DFID-0.3.0-verification.txt) and source | [SHA256SUMS](0.3.0/SHA256SUMS) |
| [0.2.0](https://github.com/clickbytes/DFID/releases/tag/sim-v0.2.0) | 3b6d975 | Depth study, flow diagram and raw volume example | [SHA256SUMS](0.2.0/SHA256SUMS) |
| [0.1.0](https://github.com/clickbytes/DFID/releases/tag/sim-v0.1.0) | 9892722 | Original pilot, intermediate source snapshots, implementation flow and replay | [SHA256SUMS](0.1.0/SHA256SUMS) |

## Research data

[Adaptive observation data v1](adaptive-data-v1/README.md) contains the raw synthetic counts and policy decisions for 16,515,072 sessions, plus a separate ambiguity control. [Download the four archives](https://github.com/clickbytes/DFID/releases/tag/adaptive-data-v1) individually or as a set. Use the [committed checksums](adaptive-data-v1/SHA256SUMS) and [source revision](https://github.com/clickbytes/DFID/tree/0efe981476ff0bcd5a01bcc89b2a88f53d72b844) for verification. Research data have a separate tag from the simulator.

## Historical packages

The two historical pilot archives have local SDK and checkout paths redacted in environment.txt. Their checksums reflect those edits. The recorded scientific outputs are unchanged. The 0.3.0 verification note describes the local validation before publication.

## Reproduce the 0.3.0 example

From a built checkout, run the following commands with a new output directory.

```sh
(cd releases/0.3.0/results && sha256sum --quiet -c SHA256SUMS)
./sim/dfid experiment planes releases/0.3.0/results/config.json sim/runs/release-science
```

See the [study guide](../docs/SPRINT-V03.md) for the corresponding machine settings and limits. Host timings and numerical digests can vary across environments.

## Publish future versions

Keep public deliverables in this repository. Use English for release descriptions, filenames, reports, diagrams, verification records and packaged documentation. Commit the reviewed code, English documentation, reproducible inputs, evidence and release manifest. Stage generated archives in an ignored directory under sim/runs. Attach the binaries, PDFs and larger examples to the simulator release matching the exact source commit. Include a SHA256SUMS file with the same contents as the committed manifest. Verify the uploaded files against that manifest and update the index. Keep earlier releases intact.
