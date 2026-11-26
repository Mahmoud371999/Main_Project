using System.Numerics;

namespace EPassportReader.Domain.Ecc;

public interface IECCurveParameters
{

    BigInteger P { get; }

    BigInteger A { get; }

    BigInteger B { get; }

    BigInteger Gx { get; }

    BigInteger Gy { get; }

    BigInteger Q { get; }

    BigInteger H { get; }

    string CurveName { get; }

    int CoordinateSize { get; }
}
