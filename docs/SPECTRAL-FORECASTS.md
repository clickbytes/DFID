# A guide to the spectral forecasts

**What can we recover from the photons?** The answer depends first on what we ask them to tell us. Two readings can disagree because the light sources differ, the background changed or the instrument moved. The [first console experiment](SPECTRAL-COUNT-PROTOCOL.md) tests whether the software reproduces specified count probabilities. The studies here test what those counts could mean under different assumptions.

## Which result applies?

| Question | Appropriate evidence | Where the conclusion stops |
|---|---|---|
| Did the observed spectrum change? | [F030–F036](COUNT-CONDITIONED-EXPOSURE.md) compare counts, live time and rate imbalance. | A change in the background alone can trigger a detection. |
| Can extra observing time remove every ambiguity? | [F037–F040](SOURCE-CONTRAST-BOUNDS.md) construct two physically different mixtures with identical two-bin probabilities. | A central band helps only if the background and source differ in that band. |
| Can we recognize those two scenes? | [F041–F042](BLANK-TRANSFER.md) measure the background separately. One design uses 500 blank events per path. | The rule only distinguishes the two specified scenes. |
| Can we compare unknown source mixtures? | [F043–F044](INTRINSIC-RECOVERY.md) bound intrinsic contrast in each region using science and blank counts. | Sufficient counts can exceed the actual minimum. The initial calculation assumes alignment. |
| How do we spend an hour? | [F045–F046](SCIENCE-BLANK-TIME.md) allow incomplete exposures and compare blank allocations. | A count loss and a change in spectral composition need different controls. |
| What if the source spectrum shifts relative to the background? | [F047](SHIFT-ROBUSTNESS.md) bounds residual registration error. [F048–F049](FOUR-BIN-SCORE.md) use additional spectral channels. | A wider range of possible errors can turn a detection into an unknown result. |
| Does the detector cover enough wavelengths? | [F050](DETECTOR-WINDOW.md) includes photons lost beyond the detector edges. | The calculation assumes exact symmetric boundaries and negligible electronic noise. |

A **sufficient difference** means a conservative calculation clears the specified false-alarm and power targets at that difference. A dash means the calculation could not establish the target. An **impossibility** result needs stronger evidence, such as the identical probability distributions in F038. The power values here describe synthetic populations under specified models. No instrument or galaxy has passed a validation test through these calculations.

## One comparison under changing assumptions

Keep a one-hour budget, 30% of live time on blanks, reference contrast 0.25, and source shares 0.60 and 0.50. The following numbers are the first certified differences on a grid spaced by 0.01. Each row specifies its own analysis. The rows illustrate sensitivity to assumptions. They cannot isolate the effect of one hardware change when the analysis also changes.

| Conditions | First sufficient difference | Study |
|---|---:|---|
| Aligned sources, ideal coverage, binomial intervals | 0.18 | F045 |
| Residual source shift up to 0.05 line SD, same coverage and interval approach | 0.52 | F047 |
| Same shift range, weighted four-bin score | 0.49 | F048 |
| Same shift range, separate channel boundaries for measuring background dilution | 0.35 | F049 |
| Same six-bin method, detector limited to ±4 line SD and adjusted quotas | 0.49 | F050 |

The immediate priority is to measure the wavelength range, relative alignment and background transfer of a candidate instrument. Preserve raw spectra so that different channel groupings can be compared on the same data. The [bench pilot](SPECTRAL-BENCH-PROTOCOL.md) describes the measurements. The [virtual instrument plan](VIRTUAL-INSTRUMENT-PLAN.md) keeps the software replication first.

## Reproduce F030–F050

The [reference output](evidence/F030-F050.txt) records nine groups of deterministic calculations from [211fed6](https://github.com/clickbytes/DFID/tree/211fed6a04a4de0f7b69f178557bc07d2fe467ed). Each group uses a fresh Python process. The replay joins dependent code blocks, including the timing loop and the 0.18 prediction budget for elapsed-time studies. It leaves the evaluation seeds untouched.

Run from the DFID root with that commit available locally. Review the pinned Python examples before executing them. Python 3.13.5, NumPy 2.2.4 and SciPy 1.15.3 produced 204 lines in about 25 seconds on the recorded host. An exact match has SHA-256 `d26832a928e61c696d3b4ec78182274875a8e0cfd02aece488217d0923c66a8a`. On other numerical libraries inspect any differences in tails, integer decisions and printed precision before interpreting a checksum change.

```sh
set -e
log=$(mktemp)
OPENBLAS_NUM_THREADS=1 python3 - >"$log" <<'PY'
import re, subprocess, sys
rev="211fed6a04a4de0f7b69f178557bc07d2fe467ed"
def blocks(name):
    article=subprocess.check_output(["git","show",rev+":docs/"+name+".md"],text=True)
    return re.findall(r"^```python\n(.*?)^```$",article,re.M|re.S)
pair=blocks("SPECTRAL-PAIR-FORECAST")
fixed,curve=blocks("INTRINSIC-RECOVERY")
base=fixed.split("common=")[0].replace(".2/12",".18/12")
schedule,rates=blocks("SCIENCE-BLANK-TIME")
studies=[
    (30,32,[pair[0].split("for n in (400")[0],*pair[-3:]]),
    (33,36,blocks("COUNT-CONDITIONED-EXPOSURE")),
    (37,40,blocks("SOURCE-CONTRAST-BOUNDS")),
    (41,42,blocks("BLANK-TRANSFER")),
    (43,44,[fixed,curve]),
    (45,46,[base,schedule,rates]),
    (47,47,[base,*blocks("SHIFT-ROBUSTNESS")]),
    (48,49,[base,*blocks("FOUR-BIN-SCORE")]),
    (50,50,[base,*blocks("DETECTOR-WINDOW")])]
for start,end,parts in studies:
    print(f"F{start:03d} to F{end:03d}",flush=True)
    subprocess.run([sys.executable,"-"],input="\n".join(parts),text=True,check=True)
PY
sha256sum "$log"
diff -u docs/evidence/F030-F050.txt "$log"
```
