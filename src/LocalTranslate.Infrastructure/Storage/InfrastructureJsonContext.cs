using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Words;

namespace LocalTranslate.Infrastructure.Storage;

[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    WriteIndented = true,
    IgnoreReadOnlyProperties = true)]
[JsonSerializable(typeof(CatalogDocument))]
[JsonSerializable(typeof(InstalledModelManifest))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(WordEntry[]))]
[JsonSerializable(typeof(HistoryEntry[]))]
[JsonSerializable(typeof(JsonObject))]
internal sealed partial class InfrastructureJsonContext : JsonSerializerContext;
