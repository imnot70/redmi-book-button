using System.Reflection;
using System.Runtime.InteropServices;
using RedmiBookButton.App.Input;
using Xunit;

namespace RedmiBookButton.App.Tests.Input;

public sealed class SendInputKeyboardSinkTests
{
    [Fact]
    public void NativeInputStructMatchesWindowsSize()
    {
        var inputType = typeof(SendInputKeyboardSink).GetNestedType("Input", BindingFlags.NonPublic);
        Assert.NotNull(inputType);

        var expectedSize = IntPtr.Size == 8 ? 40 : 28;
        Assert.Equal(expectedSize, Marshal.SizeOf(inputType!));
    }
}
