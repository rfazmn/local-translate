namespace LocalTranslate.Core.Models;

public sealed class ModelIntegrityException(string message) : Exception(message);
