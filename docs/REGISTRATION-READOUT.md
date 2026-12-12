# Does read noise change the choice of channels?

## Protocol

The [F056 comparison](REGISTRATION-CHOICE.md#sensitivity-to-the-analysis-and-the-channel-edges) leaves only 183 mean event intervals between two illustrative designs at equal calibration and science rates and zero transfer error. Test whether that ordering survives read noise. Keep its known 50% source share, two-path contrast target, error limits, complete wavelength coverage, fixed photon counts and calibration model. Use the best previously tested four-bin edge 2.017 and the baseline 2. Compare calibrated two-bin acquisition with summing four physical channels into two after readout. Hold throughput and the number of reads equal.

For each path assume an independent noiseless monitor supplies the number n of collected science electrons. Each physical channel adds independent zero-mean Gaussian read noise of RMS σ electrons at each of R reads. No rounding, clipping, gain error, covariance or calibration-line read penalty is included. This conditional model isolates the cost of science readout. An ordinary camera with an unknown total requires a different calculation.

Test σ = 0, 1, 3 and 5 electrons at R = 1, 16 and 64. Use the same q = 1 and τ = 0 in all rows. Reoptimize the reference count as in F055. Compare sufficient budgets, including reference events and excluding switching costs. Require the zero-noise row to reproduce F055 and F056.

## Bound

Represent a two-bin reading by weights [−1,+1]. For four physical channels collapsed after readout use [−1,−1,+1,+1]. These yield the same photon score and double the probability gap of F054. For the weighted four-bin score use [λ−1,−1,+1,1−λ]. Define s as the maximum absolute weight and W as the sum of squared weights.

A signed difference of the two mean scores has a Hoeffding variance proxy of 2s²/n for photon sampling. Independent Gaussian read errors add variance 2Rσ²W/n². The moment generating functions multiply, so a one-sided radius at tail probability p is

    2 sqrt[(s²/n + Rσ²W/n²) log(1/p)].

Use this radius above the null ceiling for the decision and the corresponding miss radius for power. Let n₀ be the unrounded sufficient count at zero read noise with those same error allocations. Solving the resulting quadratic gives

    n = ceil[(n₀ + sqrt(n₀² + 4n₀ Rσ² W/s²)) / 2].

The calibrated design pays its original reference failure allowance. Each candidate m fixes a separate n₀. The four-bin budget has no reference cost.

## Results

**F057 · Conditional noise forecast.** Entries are mean acquisition costs per path in science event intervals, including calibration where used. The zero-noise row applies to all read counts. Both zero-noise controls pass.

| Reads per path | RMS electrons | Two physical | Four grouped into two | Four weighted at 2 | Four weighted at 2.017 |
|---:|---:|---:|---:|---:|---:|
| Any tested | 0 | 20569 | 20569 | 20639 | 20386 |
| 1 | 1 | 20571 | 20573 | 20643 | 20390 |
| 1 | 3 | 20587 | 20605 | 20674 | 20422 |
| 1 | 5 | 20619 | 20669 | 20735 | 20486 |
| 16 | 1 | 20601 | 20633 | 20701 | 20450 |
| 16 | 3 | 20851 | 21122 | 21181 | 20946 |
| 16 | 5 | 21326 | 22010 | 22082 | 21876 |
| 64 | 1 | 20696 | 20821 | 20883 | 20639 |
| 64 | 3 | 21634 | 22566 | 22663 | 22474 |
| 64 | 5 | 23226 | 25262 | 25614 | 25499 |

At 16 reads and 3 electrons RMS, a physical two-channel readout beats the weighted four-bin budget at 2.017 by 95 intervals. Grouping four noisy channels after digitization costs 176 more intervals than that weighted budget. Simply adding adjacent measured channels cannot demonstrate the performance of a detector combining charge before readout.

Independent review checked all 12 settings against the error radii at each reported science budget and one event below. At 16 reads and 3 electrons RMS, physical two-channel acquisition uses 7518 reference plus 13333 science events. Grouping after readout uses 7497 plus 13625.

**Correlation control.** All weight vectors sum to zero. If each pair of channels within a read has correlation ρ while marginal RMS stays fixed, replace W by (1−ρ)W. For ρ = 0.5 at 16 reads and 3 electrons RMS, this is equivalent to using R = 8 in the formula. The four costs in table order become 20712, 20851, 20913 and 20670. The last candidate now costs 42 fewer intervals than the physical two-channel design. This assumes independent reads and paths. Adding a common offset on top of unchanged independent noise would leave the score variance unchanged.

Use matched dark and flat captures to estimate the covariance between physical channels. With covariance matrix Σ for a single read and weight vector w the per-read variance is wᵀΣw. Check correlations across reads separately. Applying the formula to a camera without an independent count monitor, or using the same read penalty for a noisy calibration centroid without testing it, would overstate what this comparison establishes.

## Replay

From the repository root at base 35b9cf3 run the following with `python3 -` (Python 3.13.5, NumPy 2.2.4, SciPy 1.15.3). The 12 settings took about 0.23 s. The search extends to 400000 reference events. At q = 1 the reference alone would exceed every reported cost beyond that limit. For the additional correlation control repeat with R = 8 and σ = 3. All settings ran without stochastic draws.

```python
from scipy.special import ndtr,ndtri
import numpy as np
from math import sqrt,log
m=np.arange(1,400001)
h=ndtri(.9975)/np.sqrt(m)
g=(ndtr(1+h)-ndtr(-1+h))/16-(ndtr(1+h)+ndtr(-1+h)-1)
two=((sqrt(log(1/.04))+sqrt(log(1/.19)))/np.where(g>0,g,np.nan))**2
def four(a):
    w=np.exp(.5*a*a)/np.cosh(a)
    def H(t):
        return 2*ndtr(t)-1-w*(ndtr(t-a)-ndtr(-t-a))
    B=H(1)-min(H(.9),H(1.1))
    s=max(1,w-1)
    gap=(.125*(H(1)-B/2)-B)/s
    return 4*(sqrt(log(20))+sqrt(log(5)))**2/gap**2, (2+2*(w-1)**2)/s**2
for R in (1,16,64):
    for sigma in (0,1,3,5):
        def cost(n,W):
            return np.ceil((n+np.sqrt(n*n+4*n*R*sigma**2*W))/2)
        calibrated=[int(np.nanmin(m+cost(two,W))) for W in (2,4)]
        assert max(calibrated)<400001
        weighted=[int(cost(*four(a))) for a in (2,2.017)]
        print(R,sigma,*calibrated,*weighted)
```
