using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using System.Text;

namespace LocalTranslate.Engines.Onnx;

internal sealed class OptimizedModel
{
    private const int FormatVersion = 1;
    private const string FolderName = "optimized";
    private const string EncoderName = "encoder";
    private const string DecoderName = "decoder";
    private const string OutputTableName = "output.bin";

    private readonly string _folder;

    private OptimizedModel(string folder) => _folder = folder;

    public string EncoderPath => Path.Combine(_folder, EncoderName + OnnxSessions.ModelExtension);
    public string DecoderPath => Path.Combine(_folder, DecoderName + OnnxSessions.ModelExtension);
    public string OutputTablePath => Path.Combine(_folder, OutputTableName);

    public static OptimizedModel GetOrCreate(string modelFolder)
    {
        var root = Path.Combine(modelFolder, FolderName);
        var folder = Path.Combine(root, Key());
        if (Directory.Exists(folder))
        {
            return new OptimizedModel(folder);
        }

        using var mutex = new Mutex(false, $@"Local\LocalTranslate.{Hash(Path.GetFullPath(modelFolder).ToUpperInvariant())}");
        Wait(mutex);
        try
        {
            if (!Directory.Exists(folder))
            {
                Delete(modelFolder);
                Create(modelFolder, folder);
            }
        }
        finally
        {
            mutex.ReleaseMutex();
        }

        return new OptimizedModel(folder);
    }

    public static void Delete(string modelFolder)
    {
        var root = Path.Combine(modelFolder, FolderName);
        try
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void Create(string modelFolder, string folder)
    {
        var partial = folder + ".partial";
        Directory.CreateDirectory(partial);
        var cutDecoder = Path.Combine(partial, "cut" + OnnxSessions.ModelExtension);
        using (var file = new MappedFile(Path.Combine(modelFolder, MarianFiles.DecoderPath)))
        {
            var graph = new DecoderGraph(file.Memory);
            graph.CutOutputLayer().Save(Path.Combine(partial, OutputTableName), TargetVocabulary.Load(modelFolder));
            graph.Save(cutDecoder);
        }

        OnnxSessions.SaveOptimized(cutDecoder, partial, DecoderName);
        File.Delete(cutDecoder);
        OnnxSessions.SaveOptimized(Path.Combine(modelFolder, MarianFiles.EncoderPath), partial, EncoderName);
        Directory.Move(partial, folder);
    }

    private static void Wait(Mutex mutex)
    {
        try
        {
            mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
        }
    }

    private static string Key()
    {
        var processor = "";
        if (X86Base.IsSupported)
        {
            var (_, _, features, _) = X86Base.CpuId(1, 0);
            var (_, extended, more, _) = X86Base.CpuId(7, 0);
            var (vector, _, _, _) = X86Base.CpuId(7, 1);
            processor = string.Create(CultureInfo.InvariantCulture, $"{features:x}|{extended:x}|{more:x}|{vector:x}");
        }

        return Hash($"{FormatVersion}|{OnnxSessions.RuntimeVersion}|{RuntimeInformation.ProcessArchitecture}|{processor}");
    }

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
