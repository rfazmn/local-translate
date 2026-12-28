using System.Text.Json.Serialization;

namespace LocalTranslate.Engines.Voices;

[JsonSerializable(typeof(KittenConfig))]
[JsonSerializable(typeof(SpellingConfig))]
[JsonSerializable(typeof(Dictionary<string, int>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class VoiceJsonContext : JsonSerializerContext;
