namespace RedmiBookButton.App.Applications;

public interface IStartMenuShortcutTargetResolver
{
    string? ResolveTargetPath(string shortcutPath);
}
