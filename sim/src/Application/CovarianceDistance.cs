namespace DFID.Sim.Application;

internal static class CovarianceDistance
{
    // Reject singular or nearly singular directions. Never drop a direction silently.
    private static bool Factor(double[,] matrix)
    {
        for (int i = 0; i < matrix.GetLength(0); i++)
        {
            for (int j = 0; j <= i; j++)
            {
                double sum = matrix[i, j];
                for (int k = 0; k < j; k++) sum -= matrix[i, k] * matrix[j, k];
                if (!double.IsFinite(sum)) return false;
                if (i == j)
                {
                    if (sum <= 1e-12 * matrix[i, i]) return false;
                    matrix[i, i] = Math.Sqrt(sum);
                }
                else matrix[i, j] = sum / matrix[j, j];
            }
        }
        return true;
    }

    public static double? Squared(double[] delta, double[][] a, double[][] b, double[][] cross)
    {
        int n = delta.Length;
        var joint = new double[2*n, 2*n];
        var diff = new double[n, n];
        for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
        {
            if (a[i][j] != a[j][i] || b[i][j] != b[j][i]) return null;
            joint[i, j] = a[i][j];
            joint[n+i, n+j] = b[i][j];
            joint[i, n+j] = joint[n+j, i] = cross[i][j];
            diff[i, j] = a[i][j] + b[i][j] - (cross[i][j] + cross[j][i]);
        }
        if (!Factor(joint) || !Factor(diff)) return null;

        var y = new double[n];
        double result = 0;
        for (int i = 0; i < n; i++)
        {
            double sum = delta[i];
            for (int j = 0; j < i; j++) sum -= diff[i, j] * y[j];
            y[i] = sum / diff[i, i];
            result += y[i] * y[i];
        }
        return double.IsFinite(result) ? result : null;
    }
}
