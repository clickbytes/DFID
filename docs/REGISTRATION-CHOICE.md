# More channels or a wavelength reference?

## Protocol

The [two-bin ambiguity](TWO-BIN-SHIFT-LIMIT.md) at h = 0.1 makes the original decision impossible uniformly over the model. Compare two ways of adding information under exactly those source and background assumptions. Keep a known source fraction of one half per path, full spectral coverage, contrast difference at least 0.25, symmetric background and independent path shifts bounded by 0.1 line SD. Require ≤5% false declarations and ≥80% power, with fixed counts per path. Use the same one-sided concentration argument for both designs. Compare sufficient budgets only.

1. Keep the two-bin score and use an independent reference line to correct the source position before detection. Include every reference photon in the cost. Require the correction to preserve background symmetry, throughput, line shape and source fraction.
2. Keep the four-bin [signed score](FOUR-BIN-SCORE.md) at edges −2, 0, +2, without a reference exposure. Charge the same science event rate as for the two-bin design, with no read noise. This arm uses no fitted shift.

Let the reference rate relative to the science rate be 0.1, 0.25, 1, 4 or 10. Assume sequential calibration and science acquisitions. Report mean acquisition time per path in units of one mean science event interval. Fixed counts imply random stopping times. This comparison excludes switching and detector overhead, so it cannot certify a fixed deadline.

## Calibrated two-bin design

Use m independent unit-width Gaussian line positions to estimate each path shift by its centroid. Assume a possible additional bounded transfer error τ = 0, 0.01 or 0.025 line SD per path. With probability at least 0.99 over the two reference samples both residuals are within

    h = τ + Φ⁻¹(0.9975) / sqrt(m).

Each of four Gaussian tails gets 0.0025. Charge a full 0.01 risk for reference failure. Conditional on success, use the [F054 gap](TWO-BIN-SHIFT-LIMIT.md#boundary) with error budgets 0.04 and 0.19. The union bound then gives the required overall guarantees. Search integer m from 1 to 200000 per path. Skip nonpositive gaps. For each rate ratio q minimize n + m/q and break ties toward smaller m. A minimum inside the grid with cost below 200001/q excludes a better point beyond it by reference cost alone.

## Four-bin design

For known source share 0.5 the mean score difference between the two paths under a null is at most B and under an alternative at least 0.5 K d − B. Thus the gap is 0.5 K d − 2B. Each individual score spans two units, twice the range of a right indicator. Use n = ceil(4 [sqrt(log(20)) + sqrt(log(5))]² / gap²) per path. This construction needs the deterministic original shift bound. There is no reference failure allocation.

## Results

**F055 · Analytical comparison at matched assumptions.** A sufficient budget for the four-bin score is 25755 science events per path. The table shows the corresponding minimized mean cost of the calibrated two-bin design in science event intervals, rounded to the nearest interval. Divide by the science rate in events per second to obtain expected seconds for one path. Double for two identical sequential paths.

| Transfer error bound τ | Reference 0.1× | 0.25× | 1× | 4× | 10× |
|---:|---:|---:|---:|---:|---:|
| 0 | 59369 | 36950 | 20569 | 13276 | 10665 |
| 0.010 | 75575 | 47033 | 26181 | 16896 | 13572 |
| 0.025 | 115878 | 72110 | 40135 | 25898 | 20802 |

At equal rates and perfect transfer, 7528 calibration events plus 13041 science events cost 5186 fewer event intervals than the four-bin budget. With just 0.01 line SD of additional possible error, the calibrated design uses 9530 plus 16651, which costs 426 more intervals. At 100 science events/s that difference is only 4.26 s per path. Acquisition overhead or unequal throughput could reverse the ordering.

For a fixed calibration budget m with n < 25755, the two budgets tie at q = m / (25755 − n). Minimize this ratio to find the rate above which some calibrated design costs less.

| τ | Reference rate at tie, relative to science | Reference m | Science n |
|---:|---:|---:|---:|
| 0 | 0.56163 | 5960 | 15143 |
| 0.010 | 1.04584 | 9788 | 16396 |
| 0.025 | 4.08386 | 28003 | 18898 |

Independent review used the error function and integer-scaled time costs and confirmed all three ties. Several integer calibration budgets can give the same cost. For example, 40 settings tie at τ = 0.025 and q = 10. The table reports costs and uses the smallest m when an allocation is quoted.

These are comparisons of sufficient budgets under conservative inequalities. They do not establish which test is statistically optimal. The reference arm assumes an actuator or acquisition process that corrects the source position while leaving the background symmetric. A common shift of the detector scale can move both. Estimate the rate ratio, time to switch and residual target error on independent captures before deciding between these designs.

## Replay and search boundary

At base af315c7 the first search through 200000 calibration events stopped on its last assertion. For τ = 0.025 and q = 10 the cost of 200001 reference events alone was insufficient to exclude an improvement beyond the grid. Extend to 400000, keeping all other settings. Every cost bound then passes. The rate ratios beyond the extended grid are at least 400001/25755, above all three reported ties. Run with `python3 -` from the root (Python 3.13.5, NumPy 2.2.4, SciPy 1.15.3, about 0.2 s). No holdouts or stochastic draws.

```python
import numpy as np
from scipy.special import ndtr,ndtri
from math import sqrt,log,ceil
lam=2/(1+np.exp(-4))
def H(t):
    return 2*ndtr(t)-1-lam*(ndtr(t-2)-ndtr(-t-2))
K=H(1)
B=K-min(H(.9),H(1.1))
gap=.125*K-2*B
four=ceil(4*(sqrt(log(20))+sqrt(log(5)))**2/gap**2)
print(K,B,gap,four)
m=np.arange(1,400001)
for tau in (0,.01,.025):
    h=tau+ndtri(.9975)/np.sqrt(m)
    A=ndtr(1+h)+ndtr(-1+h)-1
    G=ndtr(1+h)-ndtr(-1+h)
    gap=G/16-A
    n=np.ceil(((sqrt(log(1/.04))+sqrt(log(1/.19)))/np.where(gap>0,gap,np.nan))**2)
    for q in (.1,.25,1,4,10):
        cost=n+m/q
        i=np.nanargmin(n*round(q*100)+100*m)
        assert cost[i]<400001/q
        print(tau,q,m[i],int(n[i]),h[i],cost[i],four-cost[i])
    feasible=n<four
    j=np.nanargmin(m/np.where(feasible,four-n,np.nan))
    print("break-even",m[j]/(four-n[j]),m[j],n[j])
```
