# What happens when the source lines move?

## Exploratory protocol

The [one-hour example](SCIENCE-BLANK-TIME.md) assumes exact alignment. Retain its nominal rates, 30% blank split and original fixed quotas. Keep both science spectra and both blanks independent, with constant rates. Let each source spectrum move rigidly relative to its centred background by an unknown amount in [−h,h], in observed line standard deviations. Shifts may differ between apertures. These represent residual source registration errors. Whole-detector drift that also moves the background needs a separate model.

Test h = 0, 0.005, 0.01, 0.025, 0.05 and 0.10. Compare the aligned [F043 inference](INTRINSIC-RECOVERY.md) with a rule that encloses every allowed shift. First seek a failure of the aligned interpretation under equal contrasts of 0.25, moving the target by +h and reference by −h. Next require the protected rule to limit false alarms to 5% over all supported null mixtures and to certify at least 80% unconditional power at specified alternatives across the shift range. Keep the 0.01 contrast grid from F044. Count abstentions as misses. These are analytical sensitivity checks, independent of the four-cell replication and its seeds.

## Enclosing the response

For a line initially at +1, the probability of falling on the right increases from Φ(1) to Φ(1+h) at the positive endpoint and falls to Φ(1−h) at the negative endpoint. Reflection handles the other line. Write C(t) = Φ(2−t) − Φ(−2−t) for central mass at location t. C is even and decreases with positive t. Thus for either line and any mixture,

    u = max(Φ(1+h) − Φ(1), Φ(1) − Φ(1−h))
    C(1+h) ≤ central source mass ≤ C(1−h)
    |r − (1 + g f c)/2| ≤ f u.

For the projected source share use the lower science central limit, upper blank limit and largest central source mass to bound f below. Use the other three endpoints to bound f above, clipping at one. Require the upper blank limit below C(1+h). Widen the projected contrast by 2u/g on both sides before intersecting with [−1,1]. Return unknown for unbounded shares and flag incompatible observations as in F043. On the simultaneous coverage event the true f and c remain inside these sets for every allowed shift. The conditional false-alarm ceiling is still 5%.

For a power bound first enclose the generating probabilities over the full shift range, then use the low endpoint for the lower count quantile and the high endpoint for the upper. Binomial counts increase stochastically with success probability. This encloses the 82% joint prediction event for each fixed pair of shifts. Apply the protected inference to that outer box. As in F045 the quota probability gives an unconditional power floor of 80.36% wherever the contrast margin is positive. All bounds assume a deterministic shift limit. Estimating h from noisy calibration needs its own error allowance.

A [four-channel score](FOUR-BIN-SCORE.md) tests whether the same readout can reduce sensitivity to this shift.

## A false discovery and its control

**F047 · Analytical bound.** Both sources have contrast 0.25 under the null. The apparent values below follow from inserting the shifted marginal probabilities into the aligned equations. The last two columns instead evaluate the protected procedure over the entire shift interval for each aperture.

| h | Apparent target | Apparent reference | Naive null margin | First protected difference | Protected margin at difference 0.25 |
|---:|---:|---:|---:|---:|---:|
| 0 | 0.2500 | 0.2500 | −0.1574 | 0.18 | +0.0674 |
| 0.005 | 0.2540 | 0.2460 | −0.1488 | 0.21 | +0.0407 |
| 0.010 | 0.2581 | 0.2420 | −0.1402 | 0.24 | +0.0139 |
| 0.025 | 0.2704 | 0.2302 | −0.1144 | 0.34 | −0.0682 |
| 0.050 | 0.2913 | 0.2108 | −0.0718 | 0.52 | −0.2111 |
| 0.100 | 0.3354 | 0.1731 | +0.0126 | Unresolved | −0.5290 |

A **positive naive null margin** at h = 0.10 means at least 80.36% false declarations under these opposing shifts. It is a lower bound, including the risk of missing quota. The aligned interpretation admits apparent shares 0.57249 and 0.51482. These reproduce the right and central marginal probabilities. The F043 prediction argument uses only those marginals and the union bound. Matching the entire four-bin distribution is unnecessary for this failure. Independent review identified the same failure at the F043 fixed budget of 102400 science and 30000 blank events per path.

The protected rule still certifies a difference of 0.25 at h = 0.01. At h = 0.025 this certificate becomes inconclusive. The bounds deliberately allow extreme combinations of central and right fractions that a single shift might never generate. A tighter treatment could use their shared dependence on shift or information from the outer bins. A missing certificate alone cannot justify buying a new sensor.

### Replay

Use the F043 definitions through `box` with the F045 count quantile tails of 0.18/12. Run this block in the same interpreter with `python3 -` from the repository root at base 316ec40. The F043 environment evaluated all 456 protected combinations and six opposing-shift controls in about 0.44 s. The printed hit is in hundredths. Empty means unresolved.

```python
from scipy.stats import norm
from functools import lru_cache
envelope=lru_cache(None)(envelope)
def C(t):
    return norm.cdf(2-t)-norm.cdf(-2-t)
n=124389
for h in (0,.005,.01,.025,.05,.1):
    u=max(norm.cdf(1+h)-norm.cdf(1),norm.cdf(1)-norm.cdf(1-h))
    small,large=C(1+h),C(1-h)
    def protected(f,c,m):
        bl,bh=envelope(m,g)
        zl=envelope(n,g+f*(small-g))[0]
        zh=envelope(n,g+f*(large-g))[1]
        if bh>=small or zl<=bh:
            return -1,1
        fl=(zl-bh)/(large-bh)
        fh=min(1,(zh-bl)/(small-bl))
        r=(1+g*f*c)/2
        rl=envelope(n,r-f*u)[0]
        rh=envelope(n,r+f*u)[1]
        values=[(2*p-1)/(g*q) for p in (rl,rh) for q in (fl,fh)]
        return max(-1,min(values)-2*u/g),min(1,max(values)+2*u/g)
    ref=protected(.5,.25,26429)[1]
    margins=[protected(.6,(25+d)/100,21103)[0]-ref for d in range(76)]
    hits=[d for d,x in enumerate(margins) if x>0]
    assert not hits or hits==list(range(hits[0],76))
    def apparent(f,t,m):
        weights=(.375,.625)
        r=(1-f)/2+f*sum(a*norm.cdf(x+t) for a,x in zip(weights,(-1,1)))
        z=(1-f)*g+f*sum(a*C(x+t) for a,x in zip(weights,(-1,1)))
        share=(z-g)/(s-g)
        contrast=(2*r-1)/(g*share)
        assert 0<share<1 and abs(contrast)<1
        return contrast,box(n,m,share,contrast,g)
    ct,t=apparent(.6,h,21103)
    cr,r=apparent(.5,-h,26429)
    print(h,ct,cr,t[0]-r[1],hits[:1],margins[25])
```
