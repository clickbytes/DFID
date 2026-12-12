# C5 · Interval coverage by scene and density

For pointwise uncertainty in an individual slab mean under the specified independent Gaussian noise model, report the bounded measurement confidence set separately from either posterior. The measurement set met the empirical screen in all 30 supported cells. The uniform posterior passed 18 and the sparse mixture passed 4. In the 12 supported cells with true means below 0.01, both posteriors failed. The uniform prior covered 5.86–29.13% and the sparse mixture covered 19.08–45.25%.

The [frozen protocol](STRATIFIED-COVERAGE-PROTOCOL.md) used 32 new seeds and six existing synthetic scene families. A cell is a scene, noise SD and true-mean stratum. The screen accepts empirical coverage from 90% to 99% inclusive. Below 0.01, the uniform and multi-component scenes had no measurements. These six cells have no observed coverage. The experiment conditions on known noise and does not establish simultaneous, out-of-family or astronomical coverage.

| Scene | SD | True mean | Measurements | Seeds | Uniform posterior | Sparse posterior | Confidence set | Supported |
|---|---:|---|---:|---:|---:|---:|---:|---|
| uniform | 0.025 | < 0.01 | 0 | 0 | — | — | — | No |
| uniform | 0.025 | ≥ 0.01 | 32768 | 32 | 95.08% | 95.08% | 95.08% | Yes |
| uniform | 0.05 | < 0.01 | 0 | 0 | — | — | — | No |
| uniform | 0.05 | ≥ 0.01 | 32768 | 32 | 95.08% | 95.08% | 95.08% | Yes |
| uniform | 0.1 | < 0.01 | 0 | 0 | — | — | — | No |
| uniform | 0.1 | ≥ 0.01 | 32768 | 32 | 95.21% | 95.21% | 95.08% | Yes |
| gaussian-cloud | 0.025 | < 0.01 | 25026 | 32 | 27.88% (fail) | 43.65% (fail) | 95.05% | Yes |
| gaussian-cloud | 0.025 | ≥ 0.01 | 7742 | 32 | 96.36% | 49.87% (fail) | 95.21% | Yes |
| gaussian-cloud | 0.05 | < 0.01 | 25026 | 32 | 20.04% (fail) | 43.41% (fail) | 95.05% | Yes |
| gaussian-cloud | 0.05 | ≥ 0.01 | 7742 | 32 | 96.15% | 39.32% (fail) | 95.21% | Yes |
| gaussian-cloud | 0.1 | < 0.01 | 25026 | 32 | 12.50% (fail) | 43.31% (fail) | 95.05% | Yes |
| gaussian-cloud | 0.1 | ≥ 0.01 | 7742 | 32 | 94.99% | 28.75% (fail) | 95.21% | Yes |
| filaments | 0.025 | < 0.01 | 26578 | 32 | 12.40% (fail) | 19.14% (fail) | 95.10% | Yes |
| filaments | 0.025 | ≥ 0.01 | 6190 | 32 | 96.20% | 55.54% (fail) | 95.02% | Yes |
| filaments | 0.05 | < 0.01 | 26578 | 32 | 9.03% (fail) | 19.10% (fail) | 95.10% | Yes |
| filaments | 0.05 | ≥ 0.01 | 6190 | 32 | 96.38% | 42.76% (fail) | 95.02% | Yes |
| filaments | 0.1 | < 0.01 | 26578 | 32 | 5.86% (fail) | 19.08% (fail) | 95.10% | Yes |
| filaments | 0.1 | ≥ 0.01 | 6190 | 32 | 95.67% | 17.32% (fail) | 95.02% | Yes |
| overlapping-clouds | 0.025 | < 0.01 | 25499 | 32 | 21.15% (fail) | 33.37% (fail) | 95.03% | Yes |
| overlapping-clouds | 0.025 | ≥ 0.01 | 7269 | 32 | 96.22% | 46.91% (fail) | 95.28% | Yes |
| overlapping-clouds | 0.05 | < 0.01 | 25499 | 32 | 15.22% (fail) | 33.20% (fail) | 95.03% | Yes |
| overlapping-clouds | 0.05 | ≥ 0.01 | 7269 | 32 | 96.00% | 30.33% (fail) | 95.28% | Yes |
| overlapping-clouds | 0.1 | < 0.01 | 25499 | 32 | 9.42% (fail) | 33.10% (fail) | 95.03% | Yes |
| overlapping-clouds | 0.1 | ≥ 0.01 | 7269 | 32 | 94.81% | 12.40% (fail) | 95.28% | Yes |
| moving-cloud | 0.025 | < 0.01 | 24722 | 32 | 29.13% (fail) | 45.25% (fail) | 95.14% | Yes |
| moving-cloud | 0.025 | ≥ 0.01 | 8046 | 32 | 96.06% | 50.82% (fail) | 94.92% | Yes |
| moving-cloud | 0.05 | < 0.01 | 24722 | 32 | 20.88% (fail) | 45.05% (fail) | 95.14% | Yes |
| moving-cloud | 0.05 | ≥ 0.01 | 8046 | 32 | 95.96% | 40.59% (fail) | 94.92% | Yes |
| moving-cloud | 0.1 | < 0.01 | 24722 | 32 | 12.95% (fail) | 44.95% (fail) | 95.14% | Yes |
| moving-cloud | 0.1 | ≥ 0.01 | 8046 | 32 | 94.76% | 30.05% (fail) | 94.92% | Yes |
| multi-component | 0.025 | < 0.01 | 0 | 0 | — | — | — | No |
| multi-component | 0.025 | ≥ 0.01 | 32768 | 32 | 95.62% | 92.14% | 95.08% | Yes |
| multi-component | 0.05 | < 0.01 | 0 | 0 | — | — | — | No |
| multi-component | 0.05 | ≥ 0.01 | 32768 | 32 | 96.73% | 77.77% (fail) | 95.08% | Yes |
| multi-component | 0.1 | < 0.01 | 0 | 0 | — | — | — | No |
| multi-component | 0.1 | ≥ 0.01 | 32768 | 32 | 97.00% | 57.13% (fail) | 95.08% | Yes |

Empty confidence sets count as misses. The [archive](../sim/evidence/stratified-coverage-v1) retains hit counts and empty counts for each paired seed case. Run from a built checkout with a fresh output directory.

```sh
./sim/dfid experiment stratified-coverage --output sim/runs/stratified
(cd sim/runs/stratified && sha256sum --quiet -c SHA256SUMS)
python3 sim/tests/stratified_coverage.py
python3 sim/tests/stratified_coverage.py --table
```
