// Independent likelihood and posterior oracle. Split at the mode, integrate the
// unnormalized likelihood by adaptive Simpson quadrature in the ORIGINAL coordinates.
// Scaling by the likelihood at the support mode cancels in all reported comparisons.
internal static class Quadrature
{
    internal static double Integrate(double reading, double sd, double start, double stop, int moment = 0)
    {
        double peak = Math.Clamp(reading, 0, 1);
        double split = Math.Clamp(peak, start, stop);
        // Include a sample inside even the narrowest boundary layer, since the first
        // moment integrand vanishes at zero and could otherwise look identically zero.
        double width = sd * sd / (Math.Abs(reading - split) + sd);
        double lo = Math.Max(start, split - width), hi = Math.Min(stop, split + width);
        return Piece(start, lo) + Piece(lo, split) + Piece(split, hi) + Piece(hi, stop);

        double F(double m)
        {
            double density = Math.Exp((m - peak) * (reading - (m + peak) / 2) / (sd * sd));
            return moment == 0 ? density : m * density;
        }

        double Piece(double left, double right)
        {
            if (left == right) return 0;
            return Refine(left, right, F(left), F((left + right) / 2), F(right), 2e-15, 28);
        }

        double Refine(double l, double r, double fl, double fm, double fr, double tolerance, int steps)
        {
            double mid = (l + r) / 2;
            double f1 = F((l + mid) / 2), f2 = F((mid + r) / 2);
            double coarse = (r - l) * (fl + 4 * fm + fr) / 6;
            double fine = (r - l) * (fl + 4 * f1 + 2 * fm + 4 * f2 + fr) / 12;
            if (steps == 0 || Math.Abs(fine - coarse) < 15 * tolerance)
                return fine + (fine - coarse) / 15;
            return Refine(l, mid, fl, f1, fm, tolerance / 2, steps - 1)
                + Refine(mid, r, fm, f2, fr, tolerance / 2, steps - 1);
        }
    }
}
