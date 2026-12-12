namespace DFID.Sim.Application;

// The prior is constant separately on [0,c] and [c,1]. Each segment contributes its
// integrated Gaussian likelihood, posterior mean and conditional quantile function.
internal readonly struct SparseSegment
{
    private readonly double x, left, right, scale, origin, direction, qa, qb, tailLimit, curvature, integral;
    public double LogMass { get; }
    public double Mean { get; }

    public SparseSegment(double x, double noise, double lo, double hi)
    {
        left = lo;
        right = hi;
        this.x = x;
        // Reflect toward the nearest endpoint before taking survival differences.
        bool reflect = x > (lo + hi) / 2;
        origin = reflect ? hi : lo;
        direction = reflect ? -1 : 1;
        double a = direction * (origin - x) / noise;
        double b = a + (hi - lo) / noise;
        if (a <= 8)
        {
            scale = noise;
            var (q0, pdf0) = BoundedGaussian.NormalTail(a);
            var (q1, pdf1) = BoundedGaussian.NormalTail(b);
            qa = q0;
            qb = q1;
            double mass = qa - qb;
            LogMass = Math.Log(mass);
            Mean = Math.Clamp(x + direction * scale * ((pdf0 - pdf1) / mass), lo, hi);
            return;
        }

        // At large offsets integrate in t = a * distance / noise after removing the
        // common exp(-a²/2). This avoids subtracting two underflowed Gaussian CDFs.
        scale = noise / a;
        tailLimit = Math.Min(40, (hi - lo) / scale);
        curvature = 1 / (a * a);
        double first = 0;
        for (int i = 0; i < tailLimit; i++)
        {
            var cell = BoundedGaussian.Integrate(i, Math.Min(i + 1, tailLimit), -1, curvature);
            integral += cell.Area;
            first += cell.First;
        }
        LogMass = -0.5 * a * a + Math.Log(integral / a / Math.Sqrt(Math.Tau));
        Mean = Math.Clamp(origin + direction * scale * (first / integral), lo, hi);
    }

    public double Quantile(double probability)
    {
        if (probability <= 0) return left;
        if (probability >= 1) return right;
        double p = direction < 0 ? 1 - probability : probability;
        if (tailLimit > 0) return Math.Clamp(origin + direction * scale * TailQuantile(p), left, right);
        double q = (1 - p) * qa + p * qb;
        if (q is <= 0 or >= 1) return q <= 0 ? origin + direction * (right - left) : origin;
        // Outside the validated inverse approximation domain, invert on the segment.
        if (Math.Min(q, 1 - q) < 3e-18)
        {
            double lo = 0, hi = right - left;
            for (int i = 0; i < 48; i++)
            {
                double d = (lo + hi) / 2;
                if (BoundedGaussian.NormalTail((direction * (origin - x) + d) / scale).Probability > q)
                    lo = d;
                else hi = d;
            }
            return origin + direction * ((lo + hi) / 2);
        }
        return Math.Clamp(x + direction * scale * BoundedGaussian.InverseTail(q), left, right);
    }

    private double TailQuantile(double probability)
    {
        double remaining = probability * integral;
        for (int i = 0; i < tailLimit; i++)
        {
            double lo = i, hi = Math.Min(i + 1, tailLimit);
            double block = BoundedGaussian.Integrate(i, hi, -1, curvature).Area;
            if (block < remaining)
            {
                remaining -= block;
                continue;
            }
            for (int step = 0; step < 48; step++)
            {
                double mid = (lo + hi) / 2;
                if (BoundedGaussian.Integrate(i, mid, -1, curvature).Area < remaining)
                    lo = mid;
                else hi = mid;
            }
            return (lo + hi) / 2;
        }
        return tailLimit;
    }
}
