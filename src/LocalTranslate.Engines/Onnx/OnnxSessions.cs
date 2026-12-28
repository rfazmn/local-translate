using Microsoft.ML.OnnxRuntime;

namespace LocalTranslate.Engines.Onnx;

internal static class OnnxSessions
{
    public const string ModelExtension = ".onnx";

    private const string DisableTelemetryVariable = "ORT_DISABLE_TELEMETRY";
    private const string WeightsExtension = ".data";
    private const string MinimumExternalSize = "1024";
    private const int MaxThreads = 2;
    private const int MaxVoiceThreads = 4;

    static OnnxSessions()
    {
        Environment.SetEnvironmentVariable(DisableTelemetryVariable, "1");
        OrtEnv.Instance().DisableTelemetryEvents();
    }

    public static int Threads { get; } = Math.Clamp(Environment.ProcessorCount / 2, 1, MaxThreads);

    public static int VoiceThreads { get; } = Math.Clamp(Environment.ProcessorCount / 2, 1, MaxVoiceThreads);

    public static string RuntimeVersion => OrtEnv.Instance().GetVersionString();

    public static RunOptions CreateRunOptions() => new();

    public static InferenceSession Open(string path)
    {
        using var options = CreateOptions();
        options.GraphOptimizationLevel = GraphOptimizationLevel.ORT_DISABLE_ALL;
        return new InferenceSession(path, options);
    }

    public static InferenceSession OpenVoice(string path)
    {
        using var options = CreateOptions();
        options.IntraOpNumThreads = VoiceThreads;
        return new InferenceSession(path, options);
    }

    public static void SaveOptimized(string source, string folder, string name)
    {
        using var options = CreateOptions();
        options.OptimizedModelFilePath = Path.Combine(folder, name + ModelExtension);
        options.AddSessionConfigEntry("session.optimized_model_external_initializers_file_name", name + WeightsExtension);
        options.AddSessionConfigEntry("session.optimized_model_external_initializers_min_size_in_bytes", MinimumExternalSize);
        options.AddSessionConfigEntry("session.save_external_prepacked_constant_initializers", "1");
        using var session = new InferenceSession(source, options);
    }

    private static SessionOptions CreateOptions()
    {
        var options = new SessionOptions
        {
            IntraOpNumThreads = Threads,
            InterOpNumThreads = 1,
            EnableCpuMemArena = false,
            LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR,
        };
        options.AddSessionConfigEntry("session.intra_op.allow_spinning", "0");
        return options;
    }
}
