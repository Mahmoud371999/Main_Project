using System.Numerics;
using EPassportReader.Domain.Ecc;

namespace MappedGeneratorCalculation
{
    public class mapped_generator_Ĝ
    {

        private readonly IECCurveParameters _curveParams;


        private string s_hex = string.Empty;

        // OUTPUTS (CONSUMED BY Q_term_comp)
        public string G_tilde_X { get; private set; } = string.Empty;
        public string G_tilde_Y { get; private set; } = string.Empty;


        public mapped_generator_Ĝ(IECCurveParameters curveParams)
        {
            _curveParams = curveParams ?? throw new ArgumentNullException(nameof(curveParams));
        }

        public void SetDecryptedS(string decryptedS)
        {
            s_hex = decryptedS;
        }

        private static BigInteger ParseHex(string hex)
        {
            if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                hex = hex.Substring(2);

            if (hex.Length > 0 && "89ABCDEFabcdef".Contains(hex[0].ToString()))
                hex = "0" + hex;

            return BigInteger.Parse(hex, System.Globalization.NumberStyles.HexNumber);
        }

        private string ToHexString(BigInteger value)
        {
            string hex = value.ToString("X");
            int expectedLength = _curveParams.CoordinateSize * 2;

            if (hex.Length > expectedLength)
                hex = hex.Substring(hex.Length - expectedLength);
            else if (hex.Length < expectedLength)
                hex = hex.PadLeft(expectedLength, '0');
            return hex;
        }

        private class Point
        {
            public BigInteger X;
            public BigInteger Y;
            public bool IsInfinity;

            public Point()
            {
                IsInfinity = true;
            }

            public Point(BigInteger x, BigInteger y)
            {
                X = x;
                Y = y;
                IsInfinity = false;
            }
        }


        private BigInteger Mod(BigInteger x)
            => (x % _curveParams.P + _curveParams.P) % _curveParams.P;

        private BigInteger ModInverse(BigInteger x)
        {
            x = Mod(x);
            if (x.IsZero)
                throw new Exception("Modular inverse of zero");
            return BigInteger.ModPow(x, _curveParams.P - 2, _curveParams.P);
        }


        private Point PointAdd(Point P, Point Q)
        {
            if (P.IsInfinity) return Q;
            if (Q.IsInfinity) return P;

            if (P.X == Q.X && Mod(P.Y + Q.Y).IsZero)
                return new Point();

            BigInteger λ =
                (P.X == Q.X && P.Y == Q.Y)
                ? Mod((3 * P.X * P.X + _curveParams.A) * ModInverse(2 * P.Y))
                : Mod((Q.Y - P.Y) * ModInverse(Q.X - P.X));

            BigInteger x3 = Mod(λ * λ - P.X - Q.X);
            BigInteger y3 = Mod(λ * (P.X - x3) - P.Y);

            return new Point(x3, y3);
        }


        private Point ScalarMultiply(BigInteger k, Point P)
        {
            Point R = new Point();
            Point A = new Point(P.X, P.Y);

            while (k > 0)
            {
                if ((k & 1) == 1)
                    R = PointAdd(R, A);

                A = PointAdd(A, A);
                k >>= 1;
            }
            return R;
        }


        public void Run(string sharedSecretHX, string sharedSecretHY)
        {
            if (string.IsNullOrEmpty(s_hex) ||
                string.IsNullOrEmpty(sharedSecretHX) ||
                string.IsNullOrEmpty(sharedSecretHY))
            {
                Console.WriteLine("❌ Missing s or H. Cannot compute mapped generator.");
                return;
            }

            BigInteger s = ParseHex(s_hex);
            BigInteger Hx = ParseHex(sharedSecretHX);
            BigInteger Hy = ParseHex(sharedSecretHY);

            Point G = new Point(_curveParams.Gx, _curveParams.Gy);
            Point H = new Point(Hx, Hy);

            // Ĝ = s·G + H
            Point sG = ScalarMultiply(s, G);
            Point G_tilde = PointAdd(sG, H);

            G_tilde_X = ToHexString(G_tilde.X);
            G_tilde_Y = ToHexString(G_tilde.Y);

            Console.WriteLine($"\nMapped Generator Ĝ ({_curveParams.CurveName}):");
            Console.WriteLine($"Ĝ.x = {G_tilde_X}");
            Console.WriteLine($"Ĝ.y = {G_tilde_Y}");
            Console.WriteLine($"\n✅ Ĝ coordinates are {G_tilde_X.Length} hex chars ({G_tilde_X.Length / 2} bytes) each");
        }
    }
}
