using System.Runtime.ExceptionServices;
using System.Threading;
using RedmiBookButton.App.UI;
using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.App.Tests.UI;

public sealed class KeyMappingEditorControlTests
{
    [Fact]
    public void LoadedPhysicalMappingsRoundTripThroughPickers()
    {
        var expected = new[]
        {
            new KeyMapping(new KeyStroke(0xA4, 0x38, false), new KeyStroke(0xA2, 0x1D, false)),
            new KeyMapping(new KeyStroke(0xA2, 0x1D, false), new KeyStroke(0xA4, 0x38, false))
        };

        var actual = RunInSta(() =>
        {
            using var editor = new KeyMappingEditorControl();
            editor.LoadMappings(expected);
            Assert.True(editor.TryGetMappings(out var mappings, out var error), error);
            return mappings;
        });

        Assert.Equal(expected, actual);
    }

    private static T RunInSta<T>(Func<T> action)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }
}
