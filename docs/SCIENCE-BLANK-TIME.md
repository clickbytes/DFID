# How should we split a fixed observing time?

## Exploratory protocol

The [count curve](INTRINSIC-RECOVERY.md#contrast-against-science-and-blank-counts) prices source and background data in events. Here each comparison gets a clock budget. Compare a 50/50 split with blank shares from 5% to 95% of live time in five percentage point steps. Minimize the first certified intrinsic contrast difference. Report all ties, unresolved settings and the difference at the baseline. This is a design forecast, with no camera performance claim.

Keep the F044 model, shares, spectra and target contrast grid. Acquire four separate exposures in sequence, two science and two blank, with 5 s overhead each. Split science live time equally between target and reference. Do the same for blank time. Use 1800, 3600 and 7200 seconds including all four overheads. Both science paths deliver 100 expected events/s. Removing the sources leaves 40 and 50 background events/s respectively. Also test blank rates at one quarter and four times these values while preserving each normalized background spectrum. These multipliers model loss or extra calibration light. They require a separate transfer check.

Assume Poisson arrivals at constant rates, with independent spectral marks and no clipping or read noise. Before acquisition choose a quota for each exposure at the 0.005 Poisson quantile for its expected count. If any quota is missed return unknown. Otherwise use that many randomly selected events from each exposure, sampled without regard to wavelength. This intentionally discards surplus counts to simplify the proof. The quotas depend on design rates, never on realized contrast labels.

## Acceptance

The chance of missing at least one quota is ≤0.02 by the union bound under the assumed rates. Conditional on the totals, selected events follow the same spectral law. In F043 replace 0.20/12 by 0.18/12 for the count prediction tails. Keep inference tails at 0.05/12. Each positive margin now gives at least 0.98 × 0.82 = 0.8036 unconditional power at the specified alternative. The false declaration ceiling remains 5% for any null covered by the spectral model, since shortfalls cannot trigger detection. If the rates are wrong the power guarantee can fail. The calculations use no simulation seeds.

## Results

**F045 · Analytical time forecast.** All blank shares below are percentages of live time. Ranges include only the tested five-point steps. Smaller differences are better. A missing certificate means the design could not establish the target anywhere on the contrast grid.

| Elapsed | Blank rate factor | Difference at 50% | Best difference | Tied best shares (%) | Shares without certificate (%) |
|---:|---:|---:|---:|---|---|
| 30 min | 0.25 | 0.44 | 0.44 | 45–55 | 5–15, 90–95 |
| 30 min | 1 | 0.29 | 0.28 | 30–40 | 95 |
| 30 min | 4 | 0.25 | 0.22 | 15–35 | 95 |
| 60 min | 0.25 | 0.25 | 0.25 | 40–50 | 5 |
| 60 min | 1 | 0.19 | 0.18 | 25–40 | None |
| 60 min | 4 | 0.17 | 0.15 | 10–40 | None |
| 120 min | 0.25 | 0.16 | 0.16 | 35–50 | None |
| 120 min | 1 | 0.13 | 0.12 | 20–40 | None |
| 120 min | 4 | 0.11 | 0.10 | 10–35 | None |

For the nominal one-hour case with 30% blank time, each science exposure lasts 1253 s and each blank lasts 537 s. The quotas are 124389 science events per path and 21103 target and 26429 reference blank events. The first supported difference is 0.18. Moving to a 50/50 split costs one grid step. Spending just 5% on blanks raises the difference to 0.30. At 95% it rises to 0.64 because little time remains to measure either source.

Independent review using inverse beta functions reproduced all 19 nominal one-hour settings. At a difference of 0.18 the margins at 25%, 30%, 35% and 40% were +0.002545, +0.004365, +0.004221 and +0.002487. The 50% margin was −0.005118. These ties reflect the grid precision.

Freeze the allocation before inspecting the measured spectra. The design grid compares predicted performance at fixed settings. Searching for the strongest contrast in the actual data would need a separate error analysis.

### Replay

Use the [F043 definitions](INTRINSIC-RECOVERY.md#reproduce-the-table) through `box` with both occurrences of `.2/12` in the quantile line changed to `.18/12`, then run this block in the same interpreter. From the repository root at base 6179bc5, `python3 -` in the F043 environment took about 1.1 s for 171 schedules and 76 contrast values each. No missing runs.

```python
from scipy.stats import poisson
from functools import lru_cache
envelope=lru_cache(None)(envelope)
def quota(mean):
    q=int(poisson.ppf(.005,mean))
    assert poisson.cdf(q-1,mean)<=.005
    return q
def schedule(seconds,factor,percent):
    half=(seconds-20)/2
    n=quota(half*(100-percent))
    t=quota(half*percent*.4*factor)
    r=quota(half*percent*.5*factor)
    upper=box(n,r,.5,.25,g)[1]
    hits=[d for d in range(76) if box(n,t,.6,(25+d)/100,g)[0]>upper]
    if hits:
        assert hits==list(range(hits[0],76)) and hits[0]>0
    return hits[0]/100 if hits else None
for seconds in (1800,3600,7200):
    for factor in (.25,1,4):
        grid={j:schedule(seconds,factor,j) for j in range(5,100,5)}
        best=min((x for x in grid.values() if x),default=None)
        print(seconds,factor,grid[50],best,[j for j,x in grid.items() if x and x==best],
              [j for j,x in grid.items() if x is None])
```

## Protecting the comparison against rate errors

**F046 · Failure and recovery.** Keep the nominal 30% split for one hour. Vary all four true rates by the same factor while preserving their spectra. Under independent Poisson arrivals the probability of satisfying all quotas is the product of the four survival probabilities. The mandatory unknown outcome below quota makes this an **upper bound** on power for the original rule, even for an arbitrarily clear spectral signal.

| Delivered fraction of forecast | Chance of reaching all original quotas |
|---:|---:|
| 100% | 98.03% |
| 99.9% | 95.92% |
| 99.75% | 88.59% |
| 99.5% | 58.06% |
| 99% | 1.98% |
| 98% | Below 0.000001% |

An independent reviewer identified the 99.5% failure. The original quotas are close to the expected counts, especially in the two science exposures. A small reduction in rate can consume most of that gap. This is a failure of a fixed acceptance rule. The photons still contain spectral information.

### Choose one level using totals alone

Before acquisition freeze the rows below. After acquisition, use the **highest** row whose four quotas fit the observed totals, with the largest quotas at the top. Return unknown if none fits. Select exactly once, before looking at spectral marks. Use the same mark-independent sampling as above. Never retry a lower row after seeing a spectral result.

| Design rate fraction | Science quota per path | Target blank | Reference blank | First supported difference |
|---:|---:|---:|---:|---:|
| 100% | 124389 | 21103 | 26429 | 0.18 |
| 99% | 123141 | 20891 | 26162 | 0.18 |
| 95% | 118147 | 20039 | 25097 | 0.19 |
| 90% | 111906 | 18975 | 23766 | 0.19 |
| 80% | 99425 | 16847 | 21103 | 0.21 |
| 75% | 93186 | 15784 | 19773 | 0.22 |
| 50% | 62006 | 10474 | 13127 | 0.28 |

Conditioning on the totals fixes the selected row while preserving the spectral law. Thus the 5% size bound holds in each stratum and after averaging over totals. For any row, if every true rate reaches at least its design fraction, that row or a higher one is available with probability ≥0.98. Every higher row also clears the listed contrast difference on the tested grid. Conditional power is then ≥0.82. Consequently the 99.5% case recovers a lower bound of 80.36% at difference 0.18 through the 99% row. This is a different precommitted rule from F045. The result requires stable normalized spectra. For instance, dimming the source alone can change the source share and invalidate the power calculation.

Replay after defining `quota` above with the modified F043 definitions. Base a613821, same environment and command, about 0.4 s. The last three extreme losses are stress cases. Floating-point products can underflow there. No zero probability is inferred.

```python
from math import prod
means=(125300,125300,21480,26850)
def quotas(level):
    return tuple(quota(level*v) for v in means)
def complete(level,actual):
    return prod(poisson.sf(q-1,actual*v) for q,v in zip(quotas(level),means))
for level in (1,.99,.95,.9,.8,.75,.5):
    n,_,t,r=quotas(level)
    upper=box(n,r,.5,.25,g)[1]
    hits=[d for d in range(76) if box(n,t,.6,(25+d)/100,g)[0]>upper]
    assert hits==list(range(hits[0],76))
    print(level,n,t,r,hits[0]/100,complete(level,level))
for actual in (1,.999,.9975,.995,.99,.98,.95,.9,.75,.5):
    print(actual,complete(1,actual))
```
