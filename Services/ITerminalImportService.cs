namespace TerminalDictionary.Services;

public interface ITerminalImportService
{
    Task ImportAsync(CancellationToken cancellationToken = default);
}
