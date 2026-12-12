# What if the detector misses the spectral tails?

## Protocol

The [six-bin candidate](FOUR-BIN-SCORE.md#results-for-separate-edges) uses boundaries at ±3.25, ±2 and zero in line SD units, with both tails included. Test a detector that retains only [−L,L]. Compare L = 3.25, 3.5, 4, 4.5, 5, 6, 8 and unlimited coverage. Compare the four-bin control at central edge a = 2 and the six-bin candidate at a = 3.25. Keep the same pre-window rates and [one-hour 30% allocation](SCIENCE-BLANK-TIME.md#results), F049 score, Gaussian background width 2 and shift limit h = 0.05. The estimand remains the intrinsic contrast **before** window loss. Assume exact, symmetric edges and no read noise.

Require ≥80% unconditional power at specified differences and ≤5% false declarations over the model null. Recompute arrival rates and spectral probabilities after truncation. As a negative control keep the original quotas and check how often the blank alone forces an unknown outcome. Use the same contrast grid, including its 0.25 reference. This deterministic sensitivity study uses no held-out cases.

## Loss accounting

Let Cₗ(t) be the probability that a unit Gaussian with mean t falls within ±L. Source retention P lies between Cₗ(1+h) and Cₗ(1−h). Blank retention is Q = 2Φ(L/2) − 1. For pre-window share f,

    science retention = fP + (1−f)Q
    recorded source share F = fP / [fP + (1−f)Q].

Set science quotas from the lower retention limit in each path. Set blank quotas from Q. A minimum rate gives the F045 shortfall bound at all higher rates. Science and blank spectra are conditional on retention. The central blank probability becomes [2Φ(a/2) − 1]/Q. For the source use the bounds Cₐ(1+h)/Pmax and min(1, Cₐ(1−h)/Pmin). When a = L all retained photons fall in the central band and that band cannot measure F.

The signed score in the discarded tails has magnitude λ−1 and opposite signs. Define Dₗ(t) = Φ(t−L) − Φ(−t−L). Before normalizing, the retained score response of a line is

    Hₗ(t) = H(t) − (1−λ) Dₗ(t).

Use Kₗ = Hₗ(1). Since Dₗ increases, a conservative bound on absolute response error about the line centre is the F048 bound B plus (λ−1) times the larger endpoint departure of Dₗ from Dₗ(1). Call this Bₗ. Reflection gives the corresponding bound for the other line. A symmetric blank contributes zero signed mean. For recorded science mean score Y,

    |P Y / F − Kₗ c| ≤ Bₗ.

This keeps the changed relative transmission of the two lines inside the bound. Project the interval for Y through all corners of P and inferred F, then allow ±Bₗ before division by Kₗ. Use the F048 statistical radii. For prediction only, bound F using the specified true f and both endpoints of P. The inference step gets F from the central and blank observations. It never uses the true share. As before, empty feasible sets trigger an incompatibility flag and unresolved denominators give unknown.

## Results

**F050 · Analytical window check.** The third column is the chance that the reference blank alone reaches the original 26429 events. It bounds power from above if the old quotas are retained. The final two columns use new quotas and give the first supported difference on the 0.01 grid. A dash means unresolved.

| Half-width L | Blank retained | Original reference blank pass probability | Four bins | Six bins |
|---:|---:|---:|---:|---:|
| 3.25 | 89.584% | 1.20 × 10⁻⁵¹ | — | — |
| 3.5 | 91.988% | 7.01 × 10⁻²⁸ | — | — |
| 4 | 95.450% | 3.28 × 10⁻⁷ | 0.61 | 0.49 |
| 4.5 | 97.555% | 0.07345 | 0.54 | 0.40 |
| 5 | 98.758% | 0.70538 | 0.51 | 0.37 |
| 6 | 99.730% | 0.98368 | 0.50 | 0.36 |
| 8 | 99.994% | 0.99488 | 0.49 | 0.35 |
| Unlimited | 100% | 0.99503 | 0.49 | 0.35 |

Keeping 98.758% of the blank still leaves the original rule below the 80% target at L = 5, regardless of spectral separation in the science data. With updated quotas, the six-bin design retains an advantage at L = 4, although it requires a larger contrast than with complete coverage. At L = 8 the tested grid no longer resolves a difference from unlimited coverage. This does not imply zero loss.

Independent review reproduced all rows. At L = 4 the frozen design quotas for target and reference are 121998 and 121450 science events, with 20135 and 25217 blank events. The six-bin margin changes from −0.00534 at 0.48 to +0.00283 at 0.49. Rates above the design floor protect quota completion. A changed spectrum still requires a new power calculation. At L = 3.25 the selected share estimator loses its outer channels even though the ±2 boundaries still carry information.

Record both physical wavelength endpoints, throughput near the edges and how many blank events are actually recorded. Fit a separate response for asymmetric windows, varying sensitivity and detector noise. A nominal channel count alone cannot describe this effect.

## Replay

From the repository root at base 3652491 run the [F043 definitions](INTRINSIC-RECOVERY.md#reproduce-the-table) through `box` with prediction tails 0.18/12, followed by this block using `python3 -`. The same environment evaluated 16 settings and 76 contrast values each in about 0.34 s. The last column prints hits in hundredths and an empty list for an unresolved design.

```python
import numpy as np
from math import log,inf
from scipy.stats import poisson
h=.05
lam=2*norm.pdf(1)/(norm.pdf(1)+norm.pdf(3))
def C(a,t):
    return norm.cdf(a-t)-norm.cdf(-a-t)
def D(a,t):
    return norm.cdf(t-a)-norm.cdf(-t-a)
def H(t):
    return 2*norm.cdf(t)-1-lam*D(2,t)
def departure(fn):
    return max(abs(fn(1+x)-fn(1)) for x in (-h,h))
def quota(mu):
    return int(poisson.ppf(.005,mu))
for L in (3.25,3.5,4,4.5,5,6,8,inf):
    P=(C(L,1+h),C(L,1-h))
    Q=2*norm.cdf(L/2)-1
    K=H(1)+(lam-1)*D(L,1)
    B=departure(H)+(lam-1)*departure(lambda t:D(L,t))
    def limits(a,f,c,blank):
        b=(2*norm.cdf(a/2)-1)/Q
        small=C(a,1+h)/P[1]
        large=min(1,C(a,1-h)/P[0])
        if b>=small:
            return -1,1
        F=[f*p/(f*p+(1-f)*Q) for p in P]
        n=quota(125300*(f*P[0]+(1-f)*Q))
        bl,bh=envelope(quota(blank*Q),b)
        zl=envelope(n,b+F[0]*(small-b))[0]
        zh=envelope(n,b+F[1]*(large-b))[1]
        if bh>=small or zl<=bh:
            return -1,1
        shares=((zl-bh)/(large-bh),min(1,(zh-bl)/(small-bl)))
        rad=sum(sqrt(2*log(12/p)/n) for p in (.05,.18))
        truth=[u*(K*c+x)/p for u in F for p in P for x in (-B,B)]
        bounds=(np.min(truth,axis=0)-rad,np.max(truth,axis=0)+rad)
        vals=[p*y/u for p in P for y in bounds for u in shares]
        return (np.min(vals,axis=0)-B)/K,(np.max(vals,axis=0)+B)/K
    results=[]
    for a in (2,3.25):
        lo=limits(a,.6,np.arange(25,101)/100,21480)[0]
        hi=limits(a,.5,.25,26850)[1]
        hits=np.flatnonzero(lo>hi)
        assert not hits.size or np.array_equal(hits,np.arange(hits[0],76))
        results.append(hits[:1].tolist())
    print(L,Q,poisson.sf(26428,26850*Q),results)
```
