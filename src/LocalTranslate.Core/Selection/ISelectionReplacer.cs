namespace LocalTranslate.Core.Selection;

public interface ISelectionReplacer
{
    Task<ReplaceStatus> ReplaceAsync(SelectionResult selection, string text, CancellationToken cancellationToken);
}
