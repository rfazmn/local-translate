using System.Runtime.InteropServices;

namespace LocalTranslate.Engines.Onnx;

internal sealed unsafe class OutputTable : IDisposable
{
    private readonly MappedFile _file;

    public OutputTable(string path)
    {
        _file = new MappedFile(path);
        try
        {
            var data = _file.GetSpan();
            ModelSize = Take<int>(ref data, 1)[0];
            var count = Take<int>(ref data, 1)[0];
            Scale = Take<float>(ref data, 1)[0];
            Tokens = Take<int>(ref data, count);
            Bias = Take<float>(ref data, count);
            if (data.Length != (long)count * ModelSize)
            {
                throw Damaged();
            }

            Weights = (sbyte*)_file.Start + (_file.GetSpan().Length - data.Length);
        }
        catch
        {
            _file.Close();
            throw;
        }
    }

    public int ModelSize { get; }
    public float Scale { get; }
    public int[] Tokens { get; }
    public float[] Bias { get; }
    public sbyte* Weights { get; }

    public void Dispose() => _file.Close();

    private static T[] Take<T>(ref Span<byte> data, int count)
        where T : unmanaged
    {
        if (count < 0 || (long)count * sizeof(T) > data.Length)
        {
            throw Damaged();
        }

        var length = count * sizeof(T);
        var result = MemoryMarshal.Cast<byte, T>(data[..length]).ToArray();
        data = data[length..];
        return result;
    }

    private static InvalidDataException Damaged() => new("The optimized model is damaged.");
}
