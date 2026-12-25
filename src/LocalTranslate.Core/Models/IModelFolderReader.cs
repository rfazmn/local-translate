namespace LocalTranslate.Core.Models;

public interface IModelFolderReader
{
    ImportableModel Read(string folder);

    IReadOnlyList<string> ChooseFiles(string modelName, IReadOnlyCollection<string> paths);
}
