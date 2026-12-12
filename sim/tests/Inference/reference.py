"""Regenerate the optional high-precision references using Python and mpmath 1.3.0.

Run without arguments for the polynomial tables or pass --quadrature for slow independent
posterior checks. This utility prints to stdout and never overwrites source or test data.
"""
import argparse
import mpmath as mp


def scaled_tail(t):
    x = 2 * (6 + 6 * t) / (8 - 6 * t)
    return mp.erfc(x / mp.sqrt(2)) * mp.exp(x**2 / 2) / 2


def inverse_tail(t):
    r = 3 * (1 + t / 2) / (1 - t / 2)
    return -mp.sqrt(2) * mp.erfinv(2 * mp.exp(-r**2 / 2) - 1)


def coefficients():
    mp.mp.dps = 75
    for target, count in [(scaled_tail, 23), (inverse_tail, 27)]:
        print(target.__name__)
        polynomial = mp.chebyfit(target, [-1, 1], count)
        for start in range(0, count, 3):
            print('            ' + ', '.join(str(float(c)) for c in polynomial[start:start + 3]) + ',')


def reference(observation, sd):
    x, sigma = mp.mpf(observation), mp.mpf(sd)
    width = min(1, sigma**2 / -x) if x < 0 else mp.mpf(1)
    limit = min(mp.mpf(180), 1 / width)

    def likelihood(t):
        return mp.exp(x * width * t / sigma**2 - (width * t / sigma)**2 / 2)

    total = mp.quad(likelihood, [0, limit])
    mean = mp.quad(lambda t: t * likelihood(t), [0, limit]) / total * width

    def quantile(p):
        lo, hi = mp.mpf(0), limit
        for _ in range(70):
            mid = (lo + hi) / 2
            if mp.quad(likelihood, [0, mid]) < p * total:
                lo = mid
            else:
                hi = mid
        return float(width * mid)

    print(f'Check({float(x)}, {float(sigma)}, {float(mean)}, {quantile(.025)}, {quantile(.975)});', flush=True)


def checks():
    mp.mp.dps = 90
    for x, sd in [(-0.2, 0.1), (0., 0.1), (.2, .3), (.5, .8), (.499, 1.), (-8., 1.), (-8.001, 1.),
                  (.001, 1.001), (-100., 0.1), (-1e8, 1e3), (-1e12, 1e7)]:
        reference(x, sd)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--quadrature', action='store_true')
    if parser.parse_args().quadrature:
        checks()
    else:
        coefficients()
