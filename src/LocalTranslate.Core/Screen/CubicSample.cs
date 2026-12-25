using System.Numerics;

namespace LocalTranslate.Core.Screen;

internal readonly record struct CubicSample(int First, int Second, int Third, int Fourth, Vector4 Weights)
{
    public static CubicSample At(int index, double scale, int size)
    {
        var position = Math.Clamp(((index + 0.5) / scale) - 0.5, 0, size - 1);
        var second = (int)position;
        var part = (float)(position - second);
        var square = part * part;
        var cube = square * part;
        var weights = new Vector4(
            (2 * square) - cube - part,
            (3 * cube) - (5 * square) + 2,
            (4 * square) - (3 * cube) + part,
            cube - square) / 2;
        return new CubicSample(Math.Max(second - 1, 0), second, Math.Min(second + 1, size - 1), Math.Min(second + 2, size - 1), weights);
    }

    public Vector4 Mix(Vector4 first, Vector4 second, Vector4 third, Vector4 fourth) =>
        (first * Weights.X) + (second * Weights.Y) + (third * Weights.Z) + (fourth * Weights.W);
}
