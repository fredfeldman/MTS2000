using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Data;
using MTS2000.Core.Models;

namespace MTS2000.Tests;

public class FrequencyEntryTests
{
    [Fact]
    public void TypingADecimalFrequency_KeepsTheDecimalPoint()
    {
        string? text = null;
        var channel = new Channel { ReceiveFrequencyMhz = 1 };
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                RuntimeHelpers.RunClassConstructor(typeof(MTS2000.App.App).TypeHandle);
                var box = new TextBox { DataContext = channel };
                box.SetBinding(TextBox.TextProperty, new Binding(nameof(Channel.ReceiveFrequencyMhz))
                {
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });
                box.SelectAll();
                foreach (var character in "154.505")
                {
                    box.SelectedText = character.ToString();
                    box.Select(box.SelectionStart + box.SelectionLength, 0);
                }

                box.SelectAll();
                text = box.SelectedText; // what is on screen, as opposed to the Text property
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(failure);
        Assert.Equal("154.505", text);
        Assert.Equal(154.505, channel.ReceiveFrequencyMhz);
    }
}
