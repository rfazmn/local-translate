namespace LocalTranslate.Core.Models;

public sealed class ModelImportException(string message, Exception? inner = null) : Exception(message, inner);
