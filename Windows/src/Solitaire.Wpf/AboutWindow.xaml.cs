using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;

namespace Solitaire.Wpf;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        var assembly = typeof(AboutWindow).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString(3);
        VersionLabel.Text = $"Version {version} for Windows";
        ReviewText.Text = HelpGuide.ReviewRequest;
        using var reader = new StreamReader(assembly.GetManifestResourceStream("Solitaire.License")!);
        var paragraphs = reader.ReadToEnd().Trim().ReplaceLineEndings("\n").Split("\n\n");
        LicenseText.Text = string.Join("\n\n", paragraphs.Select(p => p.Replace('\n', ' ')));
    }

    void CloseDialog(object sender, RoutedEventArgs e) => Close();

    void OpenLink(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, $"Open {e.Uri} in your browser.", Title);
        }
    }
}
