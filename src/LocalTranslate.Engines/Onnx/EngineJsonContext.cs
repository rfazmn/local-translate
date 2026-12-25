using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Onnx;

[JsonSerializable(typeof(MarianConfig))]
[JsonSerializable(typeof(Dictionary<string, int>))]
internal sealed partial class EngineJsonContext : JsonSerializerContext;
