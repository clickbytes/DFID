# Can we compare unknown source mixtures?

## Exploratory protocol

The [blank screen](BLANK-TRANSFER.md) recognizes two specified scenes. A scientific comparison asks whether target contrast exceeds reference contrast when both are unknown. Here the null includes **every** contrast pair with target ≤ reference under the stated model. Seek a false declaration probability ≤5% and power ≥80% for specified alternatives. Treat unknown and incompatible outcomes as misses when computing power.

Use the [F039 four bins](SOURCE-CONTRAST-BOUNDS.md#breaking-the-ambiguity-with-a-central-wavelength-band) with independent detections and fixed totals. Each path provides n science events and m blank events. The right half and central band overlap. Count each from the same science data. The background is symmetric around the calibrated midpoint and the blank samples that same background. The two paths may have different central background fractions. Source lines are unit Gaussians centred at ±1. Assume no read noise, saturation or shift.

For one aperture let r be the probability of falling on the right, z the probability of falling in the central band and b the central probability for a blank. With source share f and intrinsic contrast c,

    g = 2Φ(1) − 1
    s = Φ(1) − Φ(−3)
    r = (1 + g f c) / 2
    z = b + f (s − b).

Use equal-tailed exact binomial intervals for r, z and b in each aperture. Allocate 0.05/12 to each of twelve tails. By the union bound all six intervals cover simultaneously with probability at least 95%, including when right and central counts are correlated. Project each box onto feasible f and c in [0,1] and [−1,1] respectively. If the b interval reaches s, abstain. Restrict recovery to the regime b < s. If no feasible values remain, flag model incompatibility. If f = 0 remains possible, return unknown. Declare an increase only when the target lower contrast exceeds the reference upper contrast. Under joint coverage a true null cannot be rejected.

Assess the F037 alternative (shares 0.60 and 0.50, contrasts 0.50 and 0.25), the F038 alternative at its actual shares, and the F038 equal-contrast witness. Start with Gaussian backgrounds of width 2. Compare n = 1600, 6400, 25600, 102400, 409600 at m = 30000 and m = n. Repeat with b = s as an ambiguity control. Use deterministic count quantiles to bound power. No reserved simulation draws, physical data or changes to the first replication.

## A sufficient count budget

**F043 · Analytical forecast.** Compare a lower limit on target contrast with an upper limit on reference contrast. The table gives a conservative lower bound on their difference for a set of outcomes having at least 80% probability under each named scene. Positive values certify at least 80% power at that scene. Negative values leave power unresolved. Entries are dimensionless margins rounded to four places. A value of −2 denotes a vacuous bound when zero source share remains possible in the reference envelope.

| Science n | Blank m | F037 increase | F038 increase | F038 equal contrast |
|---:|---:|---:|---:|---:|
| 1600 | 30000 | −0.8610 | −0.9057 | −0.9206 |
| 1600 | 1600 | −2.0000 | −2.0000 | −0.9208 |
| 6400 | 30000 | −0.4893 | −0.3753 | −0.8054 |
| 6400 | 6400 | −0.7300 | −0.5221 | −0.8081 |
| 25600 | 30000 | −0.0928 | −0.0672 | −0.4610 |
| 25600 | 25600 | −0.0996 | −0.0719 | −0.4765 |
| 102400 | 30000 | +0.0616 | +0.0682 | −0.2423 |
| 102400 | 102400 | +0.0880 | +0.0906 | −0.1947 |
| 409600 | 30000 | +0.1330 | +0.1341 | −0.1501 |
| 409600 | 409600 | +0.1705 | +0.1694 | −0.0909 |

Independent review recovered the first positive margins as 0.417985 − 0.356348 and 0.398791 − 0.330581. At 102400 science and 30000 blank events per path both increases clear the target. No tested smaller science budget provides this certificate for either increase. The method is deliberately conservative. A tighter analysis may establish power with many fewer counts. F042 asks a narrower question and cannot establish how many counts this wider comparison requires. When b = s the F038 alternatives collapse to the same distribution and the calculation gives the full contrast range.

### Why the bound holds

For each of six counts take the inclusive range between its 0.20/12 and 1 − 0.20/12 binomial quantiles. The chance of leaving any range is at most 20% in total. Every count within its range has an exact interval containing the true probability, since each excluded tail for inference is smaller at 0.05/12. Thus no such outcome can be incompatible with the generating model.

The count limits increase monotonically with the count. Combine the lower endpoint at the first count and the upper endpoint at the last. In each resulting box use f = (z − b)/(s − b), increasing in z and decreasing in b for z ≤ s. Clip the upper share at one. Where the central band alone cannot exclude zero share, conservatively allow every contrast. Otherwise compute c = (2r − 1)/(gf) at the four corners and intersect with the physical range. This encloses all individual intervals for the outcomes in the count ranges. A positive margin therefore also excludes abstention on those outcomes.

### Reproduce the table

From the repository root run the following block with `python3 -` (base 9cdacfb, Python 3.13.5, SciPy 1.15.3, about 0.34 s). All ten rows and the ambiguity control ran without seeds. For width 2 the blank central probability equals g by coincidence.

```python
from math import sqrt
from scipy.stats import binom,beta,norm
g=2*norm.cdf(1)-1
s=norm.cdf(1)-norm.cdf(-3)
e=(3.3-sqrt(3.3**2-1.2))/2
alpha=.05/12
def envelope(n,p):
    x,y=binom.ppf([.2/12,1-.2/12],n,p)
    lo=0 if x==0 else beta.ppf(alpha,x,n-x+1)
    hi=1 if y==n else beta.isf(alpha,y+1,n-y)
    assert lo<=p<=hi
    return lo,hi
def box(n,m,f,c,b):
    rl,rh=envelope(n,(1+g*f*c)/2)
    zl,zh=envelope(n,b+f*(s-b))
    bl,bh=envelope(m,b)
    if bh>=s or zl<=bh:
        return -1,1
    fl=(zl-bh)/(s-bh)
    fh=min(1,(zh-bl)/(s-bl))
    ends=[(2*r-1)/(g*u) for r in (rl,rh) for u in (fl,fh)]
    return max(-1,min(ends)),min(1,max(ends))
common=.5*(.6-e)/(.6+e)
for n in (1600,6400,25600,102400,409600):
    for m in (30000,n):
        def margin(t,r,b=g):
            return box(n,m,*t,b)[0]-box(n,m,*r,b)[1]
        a=margin((.6,.5),(.5,.25))
        w=margin((.6-e,.5),(.5+e,.25))
        h=margin((.6+e,common),(.5-e,common))
        assert h<=0 and margin((.6-e,.5),(.5+e,.25),s)==-2
        print(n,m,*[round(x,4) for x in (a,w,h)])
```

## Contrast against science and blank counts

**F044 · Exploratory design curve.** Keep F037 shares at 0.60 and 0.50 and reference contrast at 0.25. For each science count and blank budget try target contrasts of 0.25 through 1 in steps of 0.01. Record the first contrast difference giving a strictly positive F043 margin. A gap means no value on the grid cleared this sufficient condition. That leaves actual power unresolved.

![For 102400 science events per path the first certified contrast difference falls from 0.42 with 3000 blank events to 0.19 with 30000 and 0.15 with 300000.](figures/intrinsic-contrast.svg)

| Science events per path | 500 blank | 3000 blank | 30000 blank | 300000 blank |
|---:|---:|---:|---:|---:|
| 1600 | — | — | — | — |
| 3200 | — | — | — | — |
| 6400 | — | — | — | 0.74 |
| 12800 | — | — | 0.54 | 0.46 |
| 25600 | — | — | 0.36 | 0.30 |
| 51200 | — | 0.55 | 0.26 | 0.21 |
| 102400 | — | 0.42 | 0.19 | 0.15 |
| 204800 | — | 0.34 | 0.14 | 0.11 |
| 409600 | — | 0.29 | 0.11 | 0.08 |

At 102400 science events, the first extra 27000 blank events lower the sufficient contrast by 0.23. The next 270000 lower it by 0.04. A change of 0.25 clears the condition at 102400 science plus 30000 blank events per path. Even 409600 science events with 3000 blanks leave that change unresolved by this method. The 500-count screen from F042 addresses only two specified hypotheses. Its count budget gives no certificate here.

These are event counts. Compare time costs only after accounting for the rates in the two exposures, read overhead and calibration transfer. The graph assumes the blank spectrum remains stable throughout. It does not cover wavelength shifts, detector noise or a distribution of galaxies.

Use the definitions through `box` above followed by this block with `python3 -` at base 7642617. The same environment evaluated all 2736 combinations in about 0.4 s. Every nonempty row of hits was contiguous through contrast 1. This was checked on the grid only.

```python
from functools import lru_cache
envelope=lru_cache(None)(envelope)
for n in [1600*2**i for i in range(9)]:
    row=[]
    for m in (500,3000,30000,300000):
        upper=box(n,m,.5,.25,g)[1]
        hits=[d for d in range(76) if box(n,m,.6,(25+d)/100,g)[0]>upper]
        if hits:
            assert hits==list(range(hits[0],76)) and hits[0]>0
        row.append(hits[0]/100 if hits else None)
    print(n,row)
```
