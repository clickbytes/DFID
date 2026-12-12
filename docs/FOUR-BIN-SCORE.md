# Can four channels suppress wavelength drift?

## Protocol

The [shift forecast](SHIFT-ROBUSTNESS.md) uses the left and right totals plus the total inside the central band. It discards which side the outer photons landed on. Keep that information with a signed score computed from the same four counts. Compare its systematic error with the usual right-minus-left score for h up to 0.1 line SD. Require an explicit finite-shift bound and quantify the statistical cost. First assume known source shares to isolate the effect. Then restore the blank and central-band uncertainty of F047.

Retain the nominal one-hour quotas, independent detections and both spectral templates. The blank stays symmetric, the source moves within each path and the two paths may move differently. Evaluate h = 0, 0.005, 0.01, 0.025, 0.05 and 0.1. Compare sufficient contrast differences on the F047 grid. A usable rule needs ≤5% false declarations over the model null and ≥80% unconditional power at the specified changes. This is exploratory analytical work. No new readout, random draws or held-out trials.

## Score construction

For one event define A = +1 on the right and −1 on the left. Let V equal A in the two outer bins and zero inside [−2,2]. Form S = A − λV. For a unit Gaussian line centred at t the mean score is

    H(t) = 2Φ(t) − 1 − λ [Φ(t−2) − Φ(−t−2)]
    λ = 2φ(1) / (φ(1) + φ(3)).

The derivative is 2φ(t)[1 − λ exp(−2) cosh(2t)]. This choice makes it zero at both nominal line centres ±1. The score is odd, so any symmetric background has mean zero. On the positive axis H increases up to 1 and then decreases. For either line the largest absolute departure from its nominal score in the tested interval is therefore

    B(h) = H(1) − min(H(1−h), H(1+h)).

Write K = H(1). For source share f and intrinsic contrast c the expected score differs from f K c by at most f B(h). Thus the inferred contrast at a known share has absolute systematic error at most B(h)/K at the population level. For A alone use K = g and twice the F047 probability bound u in place of B, since A is a signed difference. This is a finite perturbation check alongside the [local information calculation](SPECTRAL-READOUT-INFORMATION.md).

## Finite count comparison

Both A and S lie in [−1,1] because λ ≈ 1.96403. Use the same Hoeffding bounds for both. In the **known-share** comparison divide each path's sample mean by its known share and subtract reference from target. For a one-sided tail probability p use radius

    L(p) = sqrt(2 (0.60⁻² + 0.50⁻²) log(1/p) / n).

At any null the expected difference is at most 2B. Declare an increase above 2B + L(0.05). At contrast difference d the expected difference is at least Kd − 2B. Therefore Kd > 4B + L(0.05) + L(0.18) suffices for at least 82% power given quotas. Retain the same four quotas for comparison, even though the known-share formula needs no blank data.

In the **estimated-share** comparison use the F047 central and blank intervals. Replace the right probability by mean score with per-tail radius sqrt(2 log(12/p)/n), using p = 0.05 for inference and 0.18 for prediction. Divide the mean interval by K times the allowed share, taking all corners. Widen by B/K on each side and intersect with [−1,1]. For the prediction envelope include the true shift bias fB in addition to both statistical radii. The twelve-tail union bound requires no independence between central counts and scores. The four quota requirements give the same unconditional floor of 80.36% for either method.

| h | A bias bound | S bias bound | Known share A | Known share S | Estimated share A | Estimated share S |
|---:|---:|---:|---:|---:|---:|---:|
| 0 | 0 | 0 | 0.05 | 0.09 | 0.21 | 0.30 |
| 0.005 | 0.003553 | 0.000031 | 0.07 | 0.09 | 0.24 | 0.31 |
| 0.010 | 0.007124 | 0.000125 | 0.08 | 0.09 | 0.27 | 0.33 |
| 0.025 | 0.017943 | 0.000781 | 0.12 | 0.09 | 0.37 | 0.38 |
| 0.050 | 0.036329 | 0.003123 | 0.20 | 0.10 | 0.56 | 0.49 |
| 0.100 | 0.074426 | 0.012491 | 0.35 | 0.14 | — | — |

**F048.** Bias bounds are per aperture, rounded to six places. The last four columns give the first certified contrast difference on the grid. A dash means unresolved through 0.75. With exact alignment the weighted score costs sensitivity because its gain falls from 0.68269 to 0.37374. At h = 0.05 it reduces the systematic bound by more than a factor of eleven. This helps most when the source shares are independently known. With estimated shares the central-band measurement still responds to shift. The binomial limits in F047 are tighter for A than the common Hoeffding construction here. At h = 0.05 they give 0.52, compared with 0.49 for S here.

Independent review confirmed all grid entries. At h = 0.05 the estimated-share margin for S moves from −0.00460 at 0.48 to +0.00328 at 0.49.

Compare both scores offline on identical stored counts. Preselect the primary rule before testing a new session. Taking whichever score yields a detection would invalidate the individual false-alarm bounds. A different line width or asymmetric background can remove the cancellation.

### Replay

Use the F043 definitions through `box` with prediction tails 0.18/12 as in [F045](SCIENCE-BLANK-TIME.md#replay). Run this block in the same interpreter with `python3 -` at base 055a8ba. The F043 environment took about 0.44 s for all 12 settings. The last two outputs per row report grid steps in hundredths, with an empty list for an unresolved estimated-share result.

```python
from math import log
from functools import lru_cache
envelope=lru_cache(None)(envelope)
n=124389
lam=2*norm.pdf(1)/(norm.pdf(1)+norm.pdf(3))
print(lam)
def C(t):
    return norm.cdf(2-t)-norm.cdf(-2-t)
for weight in (0,lam):
    def H(t):
        return 2*norm.cdf(t)-1-weight*(norm.cdf(t-2)-norm.cdf(-t-2))
    K=H(1)
    print(K)
    for h in (0,.005,.01,.025,.05,.1):
        B=max(abs(H(1)-H(1+x)) for x in (-h,h))
        scale=sqrt(2*(.6**-2+.5**-2)/n)
        known=(4*B+scale*(sqrt(log(1/.05))+sqrt(log(1/.18))))/K
        def interval(f,c,m):
            bl,bh=envelope(m,g)
            small,large=C(1+h),C(1-h)
            zl=envelope(n,g+f*(small-g))[0]
            zh=envelope(n,g+f*(large-g))[1]
            if bh>=small or zl<=bh:
                return -1,1
            fl=(zl-bh)/(large-bh)
            fh=min(1,(zh-bl)/(small-bl))
            width=f*B+sum(sqrt(2*log(12/p)/n) for p in (.05,.18))
            ends=[(f*K*c+x)/(q*K) for x in (-width,width) for q in (fl,fh)]
            return max(-1,min(ends)-B/K),min(1,max(ends)+B/K)
        ref=interval(.5,.25,26429)[1]
        hits=[d for d in range(76) if interval(.6,(25+d)/100,21103)[0]>ref]
        assert not hits or hits==list(range(hits[0],76))
        print(h,B/K,known, int(known*100)+1,hits[:1])
```
