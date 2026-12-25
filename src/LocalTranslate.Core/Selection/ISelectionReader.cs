namespace LocalTranslate.Core.Selection;

public interface ISelectionReader
{
    Task<SelectionResult> ReadAsync(CancellationToken cancellationToken);
}
