# Can a blank exposure protect a spectral comparison?

An optical blank records background light with the test sources off. A dark frame measures a covered detector. Only the optical blank samples where background photons land in the spectrum. This exploratory calculation asks what a blank could buy us if its spectrum transfers to the measurement.

## Decision and scope

Continue the [F040 two-scene comparison](SOURCE-CONTRAST-BOUNDS.md#when-both-apertures-see-the-same-background). Assume independent detections, fixed totals, stable line profiles and no electronic noise. Each science path supplies 1600 events. The blank contributes m additional events per path. The background central fractions bT and bR can vary separately over the F040 width range 1.90–2.10. Define D = bR − bT, measured in probability units. Estimate it by the difference in blank central counts divided by m.

The F040 cutoff of −3 works across this range but misses many changes. Try a more sensitive cutoff of 11. If the estimated D exceeds 0.01, return **unknown**. Otherwise declare the alternative when the science central counts satisfy T − R ≤ 11. A large positive D is dangerous because it pushes T − R down even in the equal-contrast scene. This one-sided screen does not certify matching paths.

Check false alarms ≤5% for every allowed background pair and power ≥80% for matched backgrounds. Both denominators include unknown outcomes. Check small mismatches separately and keep the unprotected rule as a negative control. The cutoffs were explored on the model. There is no held-out performance claim and no change to the [frozen replication](SPECTRAL-COUNT-PROTOCOL.md).

## Calibration budget

For D ≤ 0.02 the chance of a joint declaration cannot exceed the science test's rejection probability. For D > 0.02 the chance cannot exceed the chance of passing the blank screen. The two bounds apply to disjoint parameter ranges, so take their maximum.

The estimate is a sum of 2m independent signed indicators divided by m. Each term has range length 1/m. The one-sided Hoeffding bound at distance h is exp(−m h²). A 0.01 margin at 5% therefore needs at least ceil(log(20)/0.01²) = 29,958 events per path for this bound. Round up to 30,000. This is a sufficient budget for this argument. Tighter probability calculations may need fewer detections.

For |D| ≤ δ < 0.01 the probability of passing the blank screen is at least 1 − exp(−m (0.01 − δ)²). Multiply by the science power floor using conditional independence of blank and science samples at fixed background. If the optics change between exposures the common parameters may no longer apply.

## Results for stable blanks

| Allowed absolute difference δ | Science power floor | Power floor counting unknowns as misses |
|---:|---:|---:|
| 0 | 89.91% | 85.43% |
| 0.001 | 89.41% | 81.54% |
| 0.002 | 88.88% | 75.85% |

**F041.** The false-alarm ceiling is max(4.65%, 4.98%) = 4.98%. The matched case clears both targets at a price of 60,000 blank detections for 3200 science detections. At δ = 0.002 the bound is inconclusive. The actual probability could exceed the floor. Without the screen the science rule alone gives 13.95% false alarms at bT = low and bR = high. If blank light comes from a different path, that failure can return.

For verification, partition the bR interval into 400 cells [x,y]. A higher bR or lower bT increases rejection. For D ≤ 0.02 the most adverse enclosing corner uses bR = y, bT = max(low, x − 0.02). For power use bR = x, bT = min(high, y + δ). These enclosures include intermediate points. Independent review reversed the summation order and confirmed the matched result. At bR = high and bT = high − 0.02 raising k to 12 violates the science-only 5% bound.

Run the block with `python3 -` from the repository root at base e4bc575. Python 3.13.5, NumPy 2.2.4 and SciPy 1.15.3 evaluate deterministic binomial sums in about one second. All rows use the same inputs and no seeds.

```python
from scipy.stats import norm,binom
import numpy as np
from math import sqrt,log,ceil
e=(3.3-sqrt(3.3**2-1.2))/2
s=norm.cdf(1)-norm.cdf(-3)
n=1600
r=np.arange(n+1)
def tail(t,u,a,k):
    pt=t+(.6+a*e)*(s-t)
    pr=u+(.5-a*e)*(s-u)
    return binom.pmf(r,n,pr) @ binom.cdf(r+k,n,pt)
low,high=2*norm.cdf(2/np.array([2.1,1.9]))-1
print(low,high)
d=.02
k=11
m=30000
edges=np.linspace(low,high,401)
cells=list(zip(edges[:-1],edges[1:]))
alpha=max(tail(max(low,x-d),y,1,k) for x,y in cells)
print(alpha,np.exp(-m*.01**2))
for delta in (0,.001,.002):
    floor=min(tail(min(high,y+delta),x,-1,k) for x,y in cells)
    print(delta,floor,floor*(1-np.exp(-m*(.01-delta)**2)))
print(tail(low,high,1,k),tail(high-d,high,1,k+1))
```
