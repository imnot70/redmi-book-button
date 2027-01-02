using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security;
using System.Text;

namespace RedmiBookButton.App.Applications;

public sealed class WindowsStartMenuShortcutTargetResolver : IStartMenuShortcutTargetResolver
{
    private static readonly Guid ShellLinkClassId = new("00021401-0000-0000-C000-000000000046");

    public string? ResolveTargetPath(string shortcutPath)
    {
        if (string.IsNullOrWhiteSpace(shortcutPath) || !File.Exists(shortcutPath))
        {
            return null;
        }

        object? shellLinkObject = null;
        try
        {
            var shellLinkType = Type.GetTypeFromCLSID(ShellLinkClassId, throwOnError: false);
            if (shellLinkType is null)
            {
                return null;
            }

            shellLinkObject = Activator.CreateInstance(shellLinkType);
            if (shellLinkObject is not IShellLinkW shellLink
                || shellLinkObject is not IPersistFile persistFile)
            {
                return null;
            }

            persistFile.Load(shortcutPath, 0);
            var targetPath = new StringBuilder(32_768);
            var result = shellLink.GetPath(targetPath, targetPath.Capacity, IntPtr.Zero, flags: 0);
            return result >= 0 && !string.IsNullOrWhiteSpace(targetPath.ToString())
                ? targetPath.ToString()
                : null;
        }
        catch (Exception exception) when (IsResolveException(exception))
        {
            return null;
        }
        finally
        {
            if (shellLinkObject is not null && Marshal.IsComObject(shellLinkObject))
            {
                Marshal.FinalReleaseComObject(shellLinkObject);
            }
        }
    }

    private static bool IsResolveException(Exception exception)
    {
        return exception is COMException
            or InvalidComObjectException
            or IOException
            or UnauthorizedAccessException
            or SecurityException
            or ArgumentException
            or PlatformNotSupportedException;
    }

    [ComImport]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        [PreserveSig]
        int GetPath(
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder filePath,
            int maximumPathLength,
            IntPtr findData,
            uint flags);
    }
}
