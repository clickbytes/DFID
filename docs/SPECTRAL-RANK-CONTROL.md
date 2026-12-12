# Can the instrument identify the closer of two candidates?

**The same two-channel observations can hide opposite winners.** In this example, keeping the outer wavelengths separate makes a decision possible. Unequal background levels can reverse it again. [Equal shares](#results-with-equal-source-shares) · [Unequal shares](#results-with-unequal-source-shares) · [Replay](#replay)

## Exploratory protocol

Connect the [two-channel ambiguity](TWO-BIN-SHIFT-LIMIT.md) to the [fingerprint comparison](FINGERPRINT-EVIDENCE-PLAN.md). Use one synthetic feature, intrinsic source contrast c, at matched support and epoch. Rank candidates A and B by absolute distance to a known template c = 0. Restrict c to [0,1] so the smaller contrast wins. The template is fixed without measurement error. This deliberately isolates one failure before adding uncertain reference data, multiple features or cross-covariance.

Use the F054 model at revision 0fc437a. The two line centres are −1 and +1 in units of one observed line standard deviation. Conditional on the fixed total n per candidate, independent events come from a symmetric centred background with probability 0.5. Otherwise the event comes from the positive line with probability (1+c)/2 or the negative line with probability (1−c)/2. Both lines have unit Gaussian width and shift together within a candidate. The two candidates can have different shifts, each bounded by 0.1. Assume full spectral coverage and no electronic noise.

1. Take the two target states from F054. Assign them to A and B, then exchange them. Check for identical two-bin count laws with opposite true winners. A procedure claiming an identifiable winner from these laws fails the control.
2. Keep the same photons and retain the side of each outer band beyond ±2. Compare with an ideal two-bin measurement after perfect registration. Give the latter free alignment as a diagnostic benchmark. Repeat for 1,600, 6,400, 25,600 and 102,400 detections per candidate. Include an exact tie and the swapped order.
3. Before looking at counts, fix a symmetric decision rule with at most 5% chance of naming either winner on a tie. Report correct, wrong and unknown frequencies over all comparisons. Seek at least 80% correct on each of the two orderings and verify the error bound. This is a proposed synthetic ranking screen. Its gap is 0.125 and its output is a winner or unknown. The [replication](SPECTRAL-COUNT-PROTOCOL.md) still tests a one-sided change of 0.25.

Evaluate the binomial probabilities numerically. No seed, reserved draw, real observation, additional sensor or simulator change is involved.

## When the correct winner changes but the data do not

**F059 · Exact negative control.** The two possible candidate states are taken from the target column of [F054](TWO-BIN-SHIFT-LIMIT.md#boundary). Write h₀ ≈ 0.0879266850 for the root in that study. The unrounded root gives exactly the same probability of a right count in each state.

| Assignment | A (contrast, shift) | B (contrast, shift) | Right probability for each | Closer to zero |
|---|---|---|---:|---|
| First | (0.125, +h₀) | (0.25, −h₀) | 0.53191349 | A |
| Swapped | (0.25, −h₀) | (0.125, +h₀) | 0.53191349 | B |

Swapping the states leaves the entire distribution of the two left/right count pairs unchanged at every exposure. A tie with both candidates in the first state also has this distribution. Under any rule using only those counts, each choice probability is unchanged across all three assignments. The probabilities of selecting A and B sum to at most one. Thus even a forced choice has at most 50% correct in the worse ordering. If the chance of naming a winner on the tie must be ≤5%, the sum can be at most 0.05 and the worse ordering gets at most **2.5% correct**. An intrinsic winner is unsupported. Report unknown even if random fluctuations make one measured fraction larger.

This example isolates the effect of measurement ambiguity on a single feature. The expected right fractions are equal. Their equality gives no licence to infer equal intrinsic contrasts. This is separate from the [S06 covariance control](FINGERPRINT-EVIDENCE-PLAN.md#sensitivity-to-shared-calibration), where the features were supplied and covariance changed the ranking.

## A positive control using the outer channels

Read four bands with boundaries at −2, 0 and +2. Count events in the outer left and inner right bands together. This reverses the vote of an event outside the centre relative to an ordinary left/right split. The binary grouping is a variant of the [F048 score](FOUR-BIN-SCORE.md#score-construction) with λ = 2 so we can evaluate it by a binomial sum. It requires the side of each outer band. Previously merged left/right counts cannot recover that information.

Let Φ be the standard normal CDF. For a Gaussian line at t the mean signed vote is H(t). For contrast c and shift u the chance of a positive vote is q.

    H(t) = 2Φ(t) − 1 − 2[Φ(t−2) − Φ(−t−2)]
    q(c,u) = 0.5 + [(1+c) H(1+u) − (1−c) H(1−u)] / 8

On [0.9,1.1] the derivative has the sign of 1 − 2 exp(−2) cosh(2t). The maximum lies at the stationary point and the minimum at an endpoint. Let M and W be the midpoint and width of this response range. Then q differs from 0.5 + c M/4 by at most W/8. M is positive. For a true tie the two positive vote probabilities differ by at most b = W/4. The same b bounds a reversal in the mean when the candidates differ. For ideal alignment with ordinary right counts use b = 0.

For positive vote counts X in A and Y in B, choose A when Y − X ≥ k, B when X − Y ≥ k, and unknown otherwise. Set k = ceil(n b + sqrt(n log(40))). For the difference of fractions, the sum of squared ranges of the 2n independent terms is 2/n. Hoeffding's inequality bounds either wrong tail by 1/40 and the chance of naming any winner on a tie by 1/20. These are conservative decision thresholds. The probability of a correct answer still depends on the pair.

### Planned failure check for background dilution

Keep the four-band rule and its original thresholds. At 102,400 events per candidate, replace the common source probability by 0.75 for A and 0.25 for B. Test both the first ordering and a tie at c = 0.125 with opposite shifts. These illustrative fractions deliberately violate calibration. Report the probability of choosing the wrong winner and the probability of declaring any winner on the tie. A winner rate over 5% on ties rules out applying the original guarantees to that setting. Do not retune on this comparison.

### Follow-up control with known source shares

After observing the failure, compare the same 102,400 events per candidate with the shares supplied exactly. Also check twice that budget, keeping the same two states and tie. The expected centred vote count scales with source share. To give both paths the same effective share of 0.75 use Z = 3(Y − n/2) − (X − n/2). Its mean is 1.5 times the equal-share mean difference. The sum of squared ranges for Z is 10n. Use the same error allocation with a cutoff of ceil(1.5 n b + sqrt(5 n log(40))). Compare against the same 80% correct and 5% tie criteria. The factor three also multiplies noise in B. Treat these as sensitivity checks with free, exact calibration.

One additional comparison holds the combined count at 204,800. Allocate one quarter to A and three quarters to B. This equalizes expected source events at 38,400 per candidate and minimizes the sum of squared ranges for the share-corrected fraction difference at this total. That sum is proportional to 1/nA + 9/nB. For nB = 3 nA the corrected statistic becomes Y − X − nA. Its expected value is 1.5 nA times the original equal-share probability difference. Use cutoff ceil(1.5 nA b + sqrt(2 nA log(40))). This follow-up compares photon allocations. Equal elapsed cost would also require equal usable rates and overheads.

### Check for dependence on candidate order

As a follow-up, exchange both source states, including their shifts, while retaining the original shares and allocations on the detector paths. Compare the correct and wrong rates in both orders at every unequal-share setting. Use the lower of the two success rates for the 80% screen and retain the same tie check. A high success rate in only one order can indicate a preference for a detector path.

## Results with equal source shares

**F060 · Analytical ranking control.** The shifted four-band probabilities of a positive vote are 0.51119207 and 0.52297469. Their ordinary right probabilities were identical. Perfect registration gives ordinary right probabilities of 0.52133405 and 0.54266809. The table includes unknown outcomes in the denominator. The final column uses two contrasts of 0.125 with zero shifts for perfect alignment and opposite shifts for four bands. The indistinguishable tie in F059 used two identical shifts.

| Design | n per candidate | k | Correct | Wrong | Unknown | Winner on tie |
|---|---:|---:|---:|---:|---:|---:|
| Perfect alignment, two bins | 1,600 | 77 | 6.66% | 0.0044% | 93.33% | 0.68% |
| | 6,400 | 154 | 38.19% | <0.001% | 61.81% | 0.66% |
| | 25,600 | 308 | 98.27% | <0.001% | 1.73% | 0.65% |
| | 102,400 | 615 | >99.99% | <0.001% | <0.001% | 0.66% |
| Opposite shifts, four bins | 1,600 | 80 | 1.59% | 0.0251% | 98.38% | 0.49% |
| | 6,400 | 163 | 6.17% | 0.0013% | 93.83% | 0.41% |
| | 25,600 | 344 | 35.56% | <0.001% | 64.44% | 0.25% |
| | 102,400 | 759 | 97.62% | <0.001% | 2.38% | 0.10% |

Both orders give identical success rates by exchange symmetry. The four-band rule first clears both targets at 102,400 on this grid. The perfect reference clears them at 25,600 but charges nothing for its calibration. These are pointwise probabilities for the specified pair. They do not establish a minimum photon count or a sensor preference.

## Results with unequal source shares

**F061 · Background and allocation sensitivity.** With source probabilities 0.75 and 0.25, the positive vote probabilities become 0.51678810 and 0.51148734. The observed ordering flips even though A is still closer. The table uses the first assignment and a separate equal-contrast control at the same shares. For source probability f, replace q by 0.5 + 2f(q − 0.5).

| Assumption | Events A / B | k | Correct | Wrong | Unknown | Winner on tie |
|---|---:|---:|---:|---:|---:|---:|
| Incorrect equal shares | 102,400 / 102,400 | 759 | <0.001% | 17.01% | 82.99% | 94.78% |
| Exact shares | 102,400 / 102,400 | 1591 | 66.77% | <0.001% | 33.23% | 0.18% |
| Exact shares, reallocated | 51,200 / 153,600 | 723 | 79.00% | <0.001% | 21.00% | 0.15% |
| Exact shares, doubled total | 204,800 / 204,800 | 2377 | 95.89% | <0.001% | 4.11% | 0.10% |

**Swapping the candidates exposes a misleading success.** With the wrong shares the rule selects B almost every time after the swap. That gives >99.99% correct for that ordering, against <0.001% in the first ordering. The rule favours the path where background dilutes the source most. With exact shares the swapped success rates are 66.77%, 79.01% and 95.89% in table order. In all four swapped cases the wrong choice rate is <0.001%. All remaining probability goes to unknown.

Spending more of the same event budget on the background-dominated candidate raises correct choices by 12.23 percentage points with exact shares. **It still misses 80%.** The exact-share rows assume information unavailable from totals alone. Under uncertain shares, reserve time for independent background measurements and propagate their uncertainty before scoring. The best split of a fixed observing time remains open.

## Replay

From the repository root, run this block on standard input with `python3 -` (base 0fc437a, Python 3.13.5, NumPy 2.2.4, SciPy 1.15.3, about 1.6 s). The calculation conditions on Y and sums the corresponding tails of X. The last four fields in each budget row are correct, wrong, unknown and winner on tie as fractions. Each swapped row gives correct, wrong and unknown for the reversed assignment at the same settings. All settings ran. A separate check integrated channel masses directly with a Gaussian background of width 2 and convolved the count distributions. It agreed at displayed precision. Very small tails use the direct binomial calculation to avoid cancellation.

```python
from math import acosh, ceil, exp, log, sqrt
import numpy as np
from scipy.optimize import brentq
from scipy.special import ndtr
from scipy.stats import binom

def right(c, t):
    return .25 + ((1+c)*ndtr(1+t) + (1-c)*ndtr(-1+t))/4

lo, hi = .125, .25
h = brentq(lambda t: right(lo,t)-right(hi,-t), 0, .1, xtol=1e-15)
assert abs(right(lo,h)-right(hi,-h)) < 1e-14

def H(t):
    return 2*ndtr(t)-1-2*(ndtr(t-2)-ndtr(-t-2))

def grouped(c, t):
    return .5 + ((1+c)*H(1+t) - (1-c)*H(1-t))/8

peak = acosh(exp(2)/2)/2
assert .9 < peak < 1.1
floor = min(H(.9),H(1.1))
width = H(peak)-floor
print(h, right(lo,h), right(hi,-h), peak, floor, width)

def rates(na,nb,a,b,weight,offset,k):
    # Choose A for weight*Y - X - offset >= k and B for the opposite tail.
    y = np.arange(nb+1)
    mass = binom.pmf(y,nb,b)
    first = np.sum(mass*binom.cdf(weight*y-offset-k,na,a))
    second = np.sum(mass*binom.sf(weight*y-offset+k-1,na,a))
    # Sum the middle interval using the nearer tail when one choice is almost certain.
    lower,upper = weight*y-offset-k,weight*y-offset+k-1
    middle = np.where(lower < na*a, binom.cdf(upper,na,a)-binom.cdf(lower,na,a),
                      binom.sf(lower,na,a)-binom.sf(upper,na,a))
    outcomes = np.array([first,second,np.sum(mass*middle)])
    assert abs(outcomes.sum()-1) < 1e-11 and min(outcomes) >= 0
    return outcomes/outcomes.sum()

for name,prob,t,bias in (("aligned",right,0,0),("four",grouped,h,width/4)):
    a,b = prob(lo,t),prob(hi,-t)
    print(name,a,b)
    for n in (1600,6400,25600,102400):
        k = ceil(n*bias+sqrt(n*log(40)))
        correct,wrong,unknown = rates(n,n,a,b,1,0,k)
        swap = rates(n,n,b,a,1,0,k)
        np.testing.assert_allclose(swap,(wrong,correct,unknown),atol=1e-11,rtol=0)
        tie = sum(rates(n,n,a,prob(lo,-t),1,0,k)[:2])
        assert wrong <= .025 and tie <= .05
        print(n,k,correct,wrong,unknown,tie)

def diluted(c,t,f):
    return .5 + 2*f*(grouped(c,t)-.5)

for na,nb,weight,offset,scale in (
    (102400,102400,1,0,1),
    (102400,102400,3,102400,1.5),
    (51200,153600,1,51200,1.5),
    (204800,204800,3,204800,1.5)):
    k = ceil(scale*na*width/4 + sqrt((na+weight**2*nb)*log(40)/2))
    a = diluted(lo,h,.75)
    def compare(c):
        return rates(na,nb,a,diluted(c,-h,.25),weight,offset,k)
    wrong,correct,unknown = rates(na,nb,diluted(hi,-h,.75),
                                 diluted(lo,h,.25),weight,offset,k)
    print(na,nb,k,*compare(hi),sum(compare(lo)[:2]))
    print("swapped",correct,wrong,unknown)
```
