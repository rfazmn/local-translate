using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;
using Microsoft.ML.OnnxRuntime;

namespace LocalTranslate.Engines.Onnx;

public sealed class OnnxMarianEngineFactory : ITranslationEngineFactory
{
    public const string BackendName = "onnx-marian";

    public string Backend => BackendName;

    public ITranslationEngine Create(InstalledModel model)
    {
        try
        {
            return new OnnxMarianEngine(model.Directory, model.Info.TargetMarker);
        }
        catch (Exception e) when (e is OnnxRuntimeException or InvalidDataException or FileNotFoundException)
        {
            OptimizedModel.Delete(model.Directory);
            return new OnnxMarianEngine(model.Directory, model.Info.TargetMarker);
        }
    }
}
