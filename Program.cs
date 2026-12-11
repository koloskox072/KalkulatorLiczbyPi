using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading.Tasks;

namespace PiParallel;

internal class Program
{
    private const int Digits = 1_000_000;
    private const int GuardDigits = 24;

    private const long A = 13_591_409;
    private const long B = 545_140_134;

    private static readonly BigInteger C3Over24 =
        BigInteger.Parse("10939058860032000");

    private readonly record struct Pqt(
        BigInteger P,
        BigInteger Q,
        BigInteger T);

    static void Main()
    {
        int cores = Environment.ProcessorCount;

        Console.WriteLine("Obliczanie PI - Chudnovsky");
        Console.WriteLine($"Cyfry: {Digits:N0}");
        Console.WriteLine($"Logiczne procesory: {cores}");

        int precision = checked(Digits + GuardDigits);
        BigInteger scale = BigInteger.Pow(10, precision);

        int terms =
            (int)Math.Ceiling(precision / 14.1816474627) + 1;

        Console.WriteLine($"Liczba wyrazów: {terms:N0}");

        var stopwatch = Stopwatch.StartNew();

        Pqt result = BinarySplitParallel(0, terms, cores);

        Console.WriteLine(
            $"Binary splitting: {stopwatch.Elapsed}");

        stopwatch.Restart();

        BigInteger sqrt = IntegerSqrt(10005 * scale * scale);

        BigInteger piScaled =
            (426880 * sqrt * result.Q) / result.T;

        Console.WriteLine(
            $"Pierwiastek i dzielenie: {stopwatch.Elapsed}");

        stopwatch.Restart();

        string formatted = piScaled
            .ToString()
            .PadLeft(precision + 1, '0');

        formatted = formatted.Insert(
            formatted.Length - precision, ".");

        string pi = formatted[..(Digits + 2)];

        Console.WriteLine(
            $"PI (pierwsze 100 cyfr): {pi[..Math.Min(102, pi.Length)]}");

        File.WriteAllText("pi.txt", pi);

        Console.WriteLine($"Formatowanie: {stopwatch.Elapsed}");
        Console.WriteLine("Obliczenia zakończone.");
    }

    private static Pqt BinarySplitParallel(
        int a, int b, int cores)
    {
        if (b - a <= 1)
            return BinarySplit(a, b);

        int chunks = Math.Min(cores * 2, b - a);
        int chunkSize = (b - a + chunks - 1) / chunks;

        Pqt[] partial = new Pqt[chunks];

        Parallel.For(
            0,
            chunks,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = cores
            },
            chunk =>
            {
                int start = a + chunk * chunkSize;
                int end = Math.Min(start + chunkSize, b);

                if (start < end)
                    partial[chunk] = BinarySplit(start, end);
            });

        Pqt result = partial[0];

        for (int i = 1; i < chunks; i++)
        {
            int start = a + i * chunkSize;

            if (start < b)
                result = Combine(result, partial[i]);
        }

        return result;
    }

    private static Pqt BinarySplit(int a, int b)
    {
        if (b - a == 1)
        {
            if (a == 0)
                return new Pqt(1, 1, A);

            BigInteger p =
                (BigInteger)(6L * a - 5) *
                (2L * a - 1) *
                (6L * a - 1);

            BigInteger q =
                (BigInteger)a * a * a * C3Over24;

            BigInteger t =
                p * (A + (BigInteger)B * a);

            if ((a & 1) != 0)
                t = -t;

            return new Pqt(p, q, t);
        }

        int mid = a + (b - a) / 2;

        Pqt left = BinarySplit(a, mid);
        Pqt right = BinarySplit(mid, b);

        return Combine(left, right);
    }

    private static Pqt Combine(Pqt left, Pqt right)
    {
        return new Pqt(
            left.P * right.P,
            left.Q * right.Q,
            left.T * right.Q + left.P * right.T);
    }

    private static BigInteger IntegerSqrt(BigInteger n)
    {
        if (n < 0)
            throw new ArgumentOutOfRangeException(nameof(n));

        if (n < 2)
            return n;

        BigInteger x = BigInteger.One <<
            (int)((n.GetBitLength() + 1) / 2);

        while (true)
        {
            BigInteger y = (x + n / x) >> 1;

            if (y >= x)
                return x;

            x = y;
        }
    }
}