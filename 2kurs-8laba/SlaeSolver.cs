namespace Lab6Slae;

internal static class SlaeSolver {
  public static double[] Gauss(double[,] A, double[] B)
  {
    int n = B.Length;
    var M = (double[,])A.Clone();
    var rhs = new double[n];
    for (int i = 0; i < n; i++) rhs[i] = -B[i];

    for (int k = 0; k < n; k++)
    {
      int p = FindPivot(M, k, k);
      CheckPivot(M, p, k);
      if (p != k) SwapRows(M, rhs, p, k);

      for (int i = k + 1; i < n; i++)
      {
        double q = M[i, k] / M[k, k];
        for (int j = k; j < n; j++) M[i, j] -= q * M[k, j];
        rhs[i] -= q * rhs[k];
      }
    }

    var X = new double[n];
    for (int i = n - 1; i >= 0; i--)
    {
      double sum = rhs[i];
      for (int j = i + 1; j < n; j++) sum -= M[i, j] * X[j];
      CheckPivot(M, i, i);
      X[i] = sum / M[i, i];
    }
    return X;
  }

  public static double[] JordanGauss(double[,] A, double[] B)
  {
    int n = B.Length;
    var M = (double[,])A.Clone();
    var rhs = new double[n];
    for (int i = 0; i < n; i++) rhs[i] = -B[i];

    for (int k = 0; k < n; k++)
    {
      int p = FindPivot(M, k, k);
      CheckPivot(M, p, k);
      if (p != k) SwapRows(M, rhs, p, k);

      double pivot = M[k, k];
      for (int j = 0; j < n; j++) M[k, j] /= pivot;
      rhs[k] /= pivot;

      for (int i = 0; i < n; i++)
      {
        if (i == k) continue;
        double q = M[i, k];
        for (int j = 0; j < n; j++) M[i, j] -= q * M[k, j];
        rhs[i] -= q * rhs[k];
      }
    }
    return rhs;
  }

  public static double[] Cramer(double[,] A, double[] B)
  {
    int n = B.Length;
    var rhs = new double[n];
    for (int i = 0; i < n; i++) rhs[i] = -B[i];

    double detA = Determinant((double[,])A.Clone());
    if (Math.Abs(detA) < 1e-12) throw new InvalidOperationException("Единственного решения нет.");

    var X = new double[n];
    for (int col = 0; col < n; col++)
    {
      var M = (double[,])A.Clone();
      for (int i = 0; i < n; i++) M[i, col] = rhs[i];
      X[col] = Determinant(M) / detA;
    }
    return X;
  }

  private static void SwapRows(double[,] M, double[] rhs, int r1, int r2)
  {
    int n = rhs.Length;
    for (int j = 0; j < n; j++)
    {
      double temp = M[r1, j];
      M[r1, j] = M[r2, j];
      M[r2, j] = temp;
    }
    double b = rhs[r1];
    rhs[r1] = rhs[r2];
    rhs[r2] = b;
  }

  private static int FindPivot(double[,] M, int col, int start)
  {
    int row = start;
    for (int i = start + 1; i < M.GetLength(0); i++)
      if (Math.Abs(M[i, col]) > Math.Abs(M[row, col])) row = i;
    return row;
  }

  private static void CheckPivot(double[,] M, int row, int col)
  {
    double max = 0;
    for (int j = col; j < M.GetLength(1); j++)
      if (Math.Abs(M[row, j]) > max) max = Math.Abs(M[row, j]);
    if (Math.Abs(M[row, col]) <= 1e-12 * Math.Max(1, max))
      throw new InvalidOperationException("Единственного решения нет.");
  }

  private static double Determinant(double[,] M)
  {
    int n = M.GetLength(0);
    double det = 1;
    int sign = 1;
    for (int k = 0; k < n; k++)
    {
      int p = k;
      for (int i = k + 1; i < n; i++)
        if (Math.Abs(M[i, k]) > Math.Abs(M[p, k])) p = i;
      if (Math.Abs(M[p, k]) < 1e-12) return 0;
      if (p != k)
      {
        for (int j = 0; j < n; j++)
        {
          double temp = M[k, j];
          M[k, j] = M[p, j];
          M[p, j] = temp;
        }
        sign = -sign;
      }

      double pivot = M[k, k];
      det *= pivot;
      for (int i = k + 1; i < n; i++)
      {
        double q = M[i, k] / pivot;
        for (int j = k + 1; j < n; j++) M[i, j] -= q * M[k, j];
      }
    }
    return sign * det;
  }
}
