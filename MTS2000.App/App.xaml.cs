using System.Configuration;
using System.Data;
using System.Windows;

namespace MTS2000.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    static App()
    {
        // By default WPF rewrites a TextBox from its bound value on every keystroke, so typing
        // "154." into a numeric field snaps back to "154" and a decimal can never be entered.
        // Must be set before the first TextBox is created.
        FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false;
    }
}

