# Can longer exposure overcome source registration error?

## Question

The [development replay](COUNT-DEVELOPMENT.md) showed that a particular two-bin rule can mistake a shift for a change in mixture. Could a better rule with enough photons always distinguish them? Compare the entire count distributions, then estimate a sufficient count budget when the distributions can be separated.

Keep the replication's line centres at ±1 observed line SD, unit Gaussian shape, independent detections, fixed totals n per path and each detection independently drawn from the symmetric background with probability one half. Let each source move separately by at most h line SD, with h between 0 and 0.1. Assume fixed shifts during exposure and no independent wavelength reference. Allow any intrinsic contrast in [−1,1] in each path. The null permits target contrast no larger than reference. The alternative requires an increase of at least d = 0.25. Unlike the four replication cells, neither absolute contrast is supplied to the decision rule.

Require at most 5% false declarations across the null and at least 80% power across the alternative. Count an unknown answer as a miss. Test h = 0, 0.01, 0.025, 0.05, 0.075, 0.08, 0.085, 0.09 and 0.1. Use a constructive indistinguishable pair for impossibility and a conservative tail bound for sufficiency. No random draws are needed.

## Boundary

With Φ the standard normal CDF define

    A(t) = Φ(1+t) + Φ(−1+t) − 1
    G(t) = Φ(1+t) − Φ(−1+t)
    p(c,t) = 0.5 + [A(t) + G(t)c] / 4.

Here p is the probability of landing on the right. It increases with shift t for every allowed contrast because it is a positive mixture of increasing CDFs. A is odd and G even. Write Δ for target minus reference right probability. For fixed h the extreme cases follow by moving the two source spectra in opposite directions.

    Largest null Δ = A(h) / 2
    Smallest alternative Δ = [d G(h) − 2 A(h)] / 4
    Gap = [d G(h) − 4 A(h)] / 4.

The gap decreases with h because A increases and G decreases for positive shifts. At the unique crossing h* choose these two worlds.

| World | Target contrast | Reference contrast | Target shift | Reference shift |
|---|---:|---:|---:|---:|
| Equal sources | 0.125 | 0.125 | +h* | −h* |
| Changed sources | 0.25 | 0 | −h* | +h* |

At d G(h*) = 4 A(h*), substituting in p gives the same target probability in both worlds and the same reference probability in both worlds. Matching the two probabilities separately gives identical joint count distributions for any n. Every h ≥ h* admits this pair. Any test that declares an increase with probability at most 5% in the first world can declare one with probability at most 5% in the second.

When the gap is positive, let D be the observed difference of right fractions. A one-sided Hoeffding tail at distance x is at most exp(−n x²), since D is the sum of 2n independent terms of range length 1/n. Declare a change at or above the largest null Δ plus sqrt(log(20)/n). It suffices that the gap reaches [sqrt(log(20)) + sqrt(log(5))] / sqrt(n). The count budget is an upper bound on the number needed by a suitable rule. The impossibility boundary, in contrast, applies to all rules using only those counts.

## How many events could be necessary?

Below h* use the same two worlds with h in place of h*. For a pair of probabilities define the Bernoulli relative entropy in natural units

    K(a,b) = a log(a/b) + (1−a) log[(1−a)/(1−b)].

Let a and b denote the two right probabilities in the changed and equal worlds respectively. For n independent detections per aperture the expected log likelihood ratio under the changed world is n times the sum of K(aᵢ,bᵢ) over both paths. Grouping data by the final yes/no decision can only reduce relative entropy. This follows by splitting the original log likelihood ratio into the ratio for the decision and the conditional ratio within each decision group. Each conditional relative entropy is nonnegative.

For a rule meeting both targets the decision divergence must be at least K(0.80,0.05), since moving the probabilities farther apart increases K in this range. Divide by the per-pair divergence to obtain a necessary count per path. Reverse the roles for a second bound and take the larger. This uses only one admissible pair of worlds, so a harder pair may raise the requirement.

## Results

**F054 · Exact ambiguity and finite count bounds.** The crossing occurs at h* ≈ 0.0879266850. Both worlds then have right probabilities 0.5319134938 in the target and 0.5106378313 in the reference. An independent calculation recovered the crossing by bisection and verified the sufficient counts at h = 0.025, 0.05 and 0.08.

| Maximum shift per path | Necessary n | Sufficient n | Inclusive count difference at sufficient n |
|---:|---:|---:|---:|
| 0 | 1045 | 4942 | 122 |
| 0.010 | 1330 | 6288 | 153 |
| 0.025 | 2037 | 9634 | 229 |
| 0.050 | 5599 | 26478 | 602 |
| 0.075 | 48117 | 227576 | 4956 |
| 0.080 | 127923 | 605040 | 13059 |
| 0.085 | 938079 | 4436919 | 94903 |
| 0.090 | Impossible | — | — |
| 0.100 | Impossible | — | — |

For example, at h = 0.025 even the best possible two-bin decision cannot meet both requirements with 1600 detections per region across the specified model. At h = 0.08 a million events in each path suffice, but increasing h to 0.09 admits a pair no exposure can resolve. Between the necessary and sufficient budgets the calculation leaves the optimal decision open.

This boundary concerns **independent bounded shifts**, known source shares of one half and unknown absolute contrasts. It is not a universal camera tolerance. A known reference contrast, common shift, more channels or independent calibration changes the experiment. The [four-bin study](FOUR-BIN-SCORE.md) uses a different uncertainty model. Its count costs should not be compared directly to this table.

A [matched design comparison](REGISTRATION-CHOICE.md) prices two ways to add the missing information.

## Replay

From the repository root at base f90874e run the block with `python3 -` (Python 3.13.5, SciPy 1.15.3). The root and count calculations each took about 0.2 s. The second loop prints both necessary bounds before rounding.

```python
from math import ceil,log,sqrt
from scipy.special import ndtr
from scipy.optimize import brentq
def A(t):
    return ndtr(1+t)+ndtr(-1+t)-1
def G(t):
    return ndtr(1+t)-ndtr(-1+t)
def p(c,t):
    return .5+(A(t)+c*G(t))/4
def gap(t):
    return G(t)/16-A(t)
root=brentq(gap,0,.1,xtol=1e-15)
for c,t in ((.25,root),(0,-root)):
    assert abs(p(.125,t)-p(c,-t))<1e-14
    print(root,p(c,-t))
for h in (0,.01,.025,.05,.075,.08,.085,.09,.1):
    if gap(h)<=0:
        print(h,"indistinguishable")
        continue
    n=ceil(((sqrt(log(20))+sqrt(log(5)))/gap(h))**2)
    k=ceil(n*A(h)/2+sqrt(n*log(20)))
    print(h,gap(h),n,k)
def kl(a,b):
    return a*log(a/b)+(1-a)*log((1-a)/(1-b))
for h in (0,.01,.025,.05,.075,.08,.085):
    null=p(.125,h),p(.125,-h)
    alt=p(.25,-h),p(0,h)
    fwd=kl(.8,.05)/sum(kl(a,b) for a,b in zip(alt,null))
    rev=kl(.05,.8)/sum(kl(a,b) for a,b in zip(null,alt))
    print(h,fwd,rev,ceil(max(fwd,rev)))
```
