# Spectral sampling addendum 1

## Scope and decision

Keep the [replication protocol](SPECTRAL-COUNT-PROTOCOL.md) cell order, seed labels, trial counts, thresholds and acceptance limits unchanged. [F051](COUNT-STREAM-AUDIT.md) and [F052](STREAM-BIN-CONTROL.md) disqualify direct adjacent seeds for this study. This addendum fixes an alternative byte layout for development and review. It does not open the evaluation labels. Keep the existing simulator, historical seeds and evidence unchanged.

The [development report](COUNT-DEVELOPMENT.md) includes a binary fixture, per-stream hashes and a scoring check.

## Stream and event layout

Use zero-based indices throughout. For cell i and aperture j assign development label 150000 + 2i + j. Aperture 0 is target and 1 is reference. A future approved evaluation uses the protocol's reserved labels in the same positions. Treat labels as stream identifiers.

1. Form the UTF-8 bytes of `dfid-v05/1|i|aperture|label` with decimal ASCII integers, no leading zeros, no final newline and the literal lowercase word `target` or `reference`. The first development key input is `dfid-v05/1|0|target|150000`. The stream key is the full 32-byte SHA-256 digest.
2. Trial t contains events e = 0 through 1599. Set k = 1600t + e. Append floor(k/4) as an eight-byte unsigned little-endian integer to the key. Hash these 40 bytes with SHA-256. Interpret the digest as four consecutive unsigned 64-bit little-endian words. Use word (k modulo 4). Each stream has 4000000 blocks. This uses all four words, unlike the first-word diagnostic in F051.
3. For word W take category W mod 16 and ordinate floor(W/2048). Discard bits 4 through 10. Categories 0–7 are background. For zero contrast, categories 8–11 are line A and 12–15 are line B. For contrast 0.25, categories 8–10 are A and 11–15 are B. Never force a fixed source count.
4. Count the event on the right exactly when the ordinate is strictly less than the threshold below. The threshold is Φ(line centre + source shift) times 2⁵³ rounded to the nearest integer. The background always uses half the range. Source shift does not move the background.

| Component | No shift | Shift +0.1 |
|---|---:|---:|
| Background | 4503599627370496 | 4503599627370496 |
| A | 1429039484972163 | 1657866223850866 |
| B | 7578159769768829 | 7785228011691088 |

These thresholds were evaluated at 70 decimal digits with `mpmath` using exact decimal inputs. For uniform words the category and ordinate are independent because they use disjoint bits. Probability rounding is at most 2⁻⁵⁴ per component. Even across 3200 events per trial a union bound on changing a decision through this rounding is below 1.8 × 10⁻¹³. This is a finite precision statement under ideal uniform sampling. A deterministic digest does not prove independence.

## Development checks before evaluation

Generate 10000 trials for each development cell. Keep a canonical binary record per aperture and trial consisting of four unsigned little-endian 16-bit integers in order (background count, A count, B count, right count). The first three must sum to 1600. Hash the resulting 80000 bytes per stream in trial order. Compare hashes under reverse traversal, different block grouping and an independent reconstruction. Preserve the first block digest and summary by stream. These development records include truth and stay outside blind inference.

Check the right probability from the categorical weights against the analytic value at tolerance 1e−12. For each of eight apertures check the total source count, total B count and total right count against binomial prediction intervals over 16000000 events. Use 0.01/48 in each tail to cover 24 checks. Also report source count variance by trial (expectation 400), target/reference right-count correlations and all four detection counts. Use the original count ranges as regression diagnostics. Investigate discrepancies without replacing seeds. Do not select or tune a rule from these checks.

The authoritative pair decision uses signed arithmetic, target right minus reference right ≥48. Test −48, 47, 48 and 49 separately. Retally all decisions by unique (cell, trial) keys, requiring 10000 complete pairs per cell. Reject duplicates, missing apertures, unknown cell names, out-of-range counts and altered tallies. Require stable results across batch sizes. Before any evaluation, review the independent .NET sampling path, compare development records, and retain every [original aggregation control](SPECTRAL-COUNT-PROTOCOL.md#question-and-controls). These development checks alone cannot complete the replication.
