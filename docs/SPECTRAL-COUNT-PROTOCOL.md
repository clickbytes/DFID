# Spectral count replication · protocol 1

This preregistered software replication uses the published [F019 and F020 examples](NEXT-RESEARCH.md). The reference predictions and Python outcomes were already public at revision ba7690a. The new random draws test implementation agreement. Physical transfer and the scientific gates remain open.

**Pre-evaluation review.** [F051](COUNT-STREAM-AUDIT.md) detected structure across development streams. Keep the table below frozen. Review the [sampling addendum](COUNT-SAMPLING.md) and development replay before opening evaluation streams. Do not pass the labels directly to System.Random.

## Question and controls

Does a second sampling path reproduce the expected alarm rates for a coherent wavelength error and a differential error? Can it distinguish an integrated-light contrast from a mean over regions?

First take (total source flux, contrast) pairs (9, +0.2) and (1, −0.6). Require integrated contrast +0.12 and unweighted mean −0.20 to absolute tolerance 1e−12. A missing second region changes support. Flag that mismatch before comparison. Zero total source flux has unknown contrast. Reject negative flux and invalid contrast outside [−1, 1].

## Count model

Use 1600 independent detections per aperture conditional on the total. The expected source share is 0.5. Sample each detection from the mixture, allowing the source count to fluctuate. Both component lines have unit Gaussian width, centred at −1 and +1 in observed line standard deviations. The source weights are (1−c)/2 and (1+c)/2. The source shift b moves both lines. The background stays symmetric. The right-bin probability is

    p(c,b) = 0.25 + 0.25 [(1+c) Φ(1+b) + (1−c) Φ(−1+b)].

Draw independent target and reference right counts. The reference contrast is zero. Even with a common shift the counting draws are independent. Compare the signed difference target minus reference with the inclusive threshold 48. Run 10,000 pairs per cell. Use independent random streams per aperture and cell, with the following fixed starting seeds. Use development seeds 150000–150007 for plumbing checks. The evaluation seeds below are reserved until review of the sampling path.

| Cell | Target c | Target b | Reference b | Target / reference seeds | Predicted rejection probability | Inclusive rejection counts |
|---|---:|---:|---:|---|---:|---:|
| Aligned null | 0 | 0 | 0 | 151000 / 151001 | 0.046531386953986 | 403–530 |
| Contrast | 0.25 | 0 | 0 | 151002 / 151003 | 0.769055644581655 | 7562–7817 |
| Differential null | 0 | 0.1 | 0 | 151004 / 151005 | 0.159837025174230 | 1489–1710 |
| Common null | 0 | 0.1 | 0.1 | 151006 / 151007 | 0.046483499603352 | 402–530 |

## Decision and replay

Compute the exact probabilities by averaging the target upper tail at reference count + 48 over the reference distribution. Use the [published Python calculation](NEXT-RESEARCH.md#independent-count-check) as the oracle. The probability of a right count should agree within 1e−12. For each cell the prediction endpoints are binomial quantiles at 0.00125 and 0.99875 using the unrounded probability. The union bound permits at most 1% probability of at least one outlier across the four counts under the declared model.

Require the aggregation controls, all four inclusive bounds and exact agreement between exported rejections and a fresh tally of individual pairs. Verify the decision at differences 47, 48 and 49 separately. Retain the protocol and source revision, runtime and generator, settings, per-pair counts, summaries and checksums. Investigate any failure on the original draws and preserve its outcome. Repeated evaluation on these seeds becomes regression evidence. A pass establishes agreement with the simplified model, even when the predicted alarm rate exceeds the intended scientific limit.
