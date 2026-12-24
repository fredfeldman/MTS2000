using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using MTS2000.App.ViewModels;

namespace MTS2000.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow() : this(new MainViewModel())
    {
    }

    internal MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.CommitCodeplugEdits = () => CommitEdits(
            ("Receive frequency", ReceiveFrequencyBox),
            ("Transmit frequency", TransmitFrequencyBox),
            ("Squelch level", SquelchLevelBox));
        viewModel.CommitRawMemoryEdits = () => CommitEdits(("Length", RawMemoryLengthBox));
        Closing += OnClosing;
    }

    /// <summary>
    /// Pushes text still being edited into the model. Needed because toolbar buttons and access
    /// keys run commands without the text box losing focus. Returns the first error, if any.
    /// </summary>
    private static string? CommitEdits(params (string Label, TextBox Box)[] fields)
    {
        string? error = null;
        foreach (var (label, box) in fields)
        {
            if (box.DataContext is null)
            {
                continue; // no channel selected
            }

            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            if (error is null && Validation.GetHasError(box))
            {
                error = $"{label}: {Validation.GetErrors(box)[0].ErrorContent}";
            }
        }

        return error;
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        if (!viewModel.ConfirmClose())
        {
            e.Cancel = true;
            return;
        }

        viewModel.Shutdown();
    }
}