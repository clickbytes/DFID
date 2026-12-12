# DFID.Sim 0.4.0-preview.2 for Linux x64

Extract the entire archive and open a terminal in the DFID directory. This package includes the .NET runtime. Run on a compatible x86-64 Linux distribution with glibc. A .NET SDK, Git checkout and Python are unnecessary for these commands.

```sh
sha256sum --quiet -c SHA256SUMS
./dfid --version
./dfid experiment --help
./dfid experiment resolution --output pilot
(cd pilot && sha256sum --quiet -c SHA256SUMS)
cat pilot/validation.json
./dfid experiment compare --universe gaussian-cloud --grid 256 --distance 1000ly \
  --reference-sd 0.05 --setup 0.05 --read-fraction 0.25 --budget 1 \
  --bank-bytes 65536 --seed 42 --output results
cat results/REPORT.md
(cd results && sha256sum --quiet -c SHA256SUMS)
```

The preview also supports `experiment noise`, `experiment overlap`, `experiment stratified-coverage`, `experiment epoch-uncertainty`, `experiment cost-frontier` and `experiment scene-transfer`. Each takes `--output NEW_DIRECTORY`. See docs/V04-RESULTS.md in the source distribution.

Choose a fresh output directory for each run. Try `--universe all` for six synthetic scenes or `--bank-bytes 128` to force a virtual local-capacity failure. Repeat only the science calculation using `./dfid experiment planes results/config.json replay`. Compare replay/scores.json and results/scores.json. For raw data and missing measurements use `./dfid experiment run --grid 64 --missing 0.2 --output dense` and pass dense/observations.json alone to `experiment infer` or `experiment sparse`.

The synthetic volume represents emission times. Results carry no forecast or claim of physical detector capability. The sparse prior has poor uncertainty coverage in the archived study. Virtual placement costs are uncalibrated. A valid execution can yield an unfavorable research result. The source distribution contains the research protocols, evidence, audits and limitations in docs/SPRINT-V04.md and docs/SPRINT-V03.md.

Keep runtime dependencies together. The files under runtime-notices apply to the bundled .NET runtime.
