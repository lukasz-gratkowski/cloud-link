using System.Diagnostics;
using CloudLink.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;

namespace CloudLink;

public sealed partial class SettingsWindow : Window
{
    readonly Settings _settings;
    // Language codes in the order LanguageBox lists them: as Windows, English, Polish.
    readonly string[] _languages = ["", "en", "pl"];
    bool _measured;

    public SettingsWindow(Settings settings, string? reason)
    {
        InitializeComponent();
        _settings = settings;
        Title = L.T("Dlg_Settings_Title");
        WindowPlacement.SetIcon(this);
        if (reason is not null)
        {
            ReasonText.Text = reason;
            ReasonCard.Visibility = Visibility.Visible;
        }
        VersionText.Text = "CloudLink " + AppInfo.Display;
        GoogleApiKeyBox.Password = settings.GoogleApiKey;
        GoogleClientIdBox.Text = settings.GoogleClientId;
        GoogleClientSecretBox.Password = settings.GoogleClientSecret;
        MicrosoftClientIdBox.Text = settings.MicrosoftClientId;
        if (Settings.BuiltInMicrosoftClientId.Length > 0)
        {
            MicrosoftIntro.Text = L.T("Dlg_Settings_MicrosoftIntroBuiltIn");
        }
        else
        {
            MicrosoftIntro.Text = L.T("Dlg_Settings_MicrosoftIntroNone");
            MicrosoftSetupButtons.Visibility = Visibility.Visible;
            MicrosoftCaption.Text = L.T("Dlg_Settings_MicrosoftIdCaption");
        }
        ParallelBox.ItemsSource = Enumerable.Range(1, 8).Select(n => n.ToString(L.Culture)).ToList();
        ParallelBox.SelectedIndex = Math.Clamp(settings.ParallelDownloads, 1, 8) - 1;
        // Language names in their own language, as Windows lists them.
        LanguageBox.ItemsSource = new List<string> { L.T("Dlg_Settings_LanguageWindows"), "English", "Polski" };
        LanguageBox.SelectedIndex = Math.Max(0, Array.IndexOf(_languages, settings.Language));
        Theme.Follow(this);
    }

    /// <summary>
    /// Opens Settings over <paramref name="owner"/>: modal, as WPF's ShowDialog, or beside it (demo pictures).
    /// Completes when it closes, saved or not.
    /// </summary>
    public Task ShowAsync(Window owner, bool modal)
    {
        _measured = FitHeight(owner);
        // Measuring before the window is on screen should work; if it did not, it is done once it is.
        if (!_measured) Root.Loaded += (_, _) => Guard.Run(() => _measured = FitHeight(owner));
        return WindowPlacement.ShowOwnedAsync(this, owner, modal, resizable: false);
    }

    bool FitHeight(Window owner)
    {
        WindowPlacement.FitHeight(this, owner, 660);
        return ((FrameworkElement)Content).DesiredSize.Height > 0;
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        string microsoftId = MicrosoftClientIdBox.Text.Trim();
        if (microsoftId.Length > 0 && !Guid.TryParse(microsoftId, out _))
        {
            MicrosoftError.Text = L.T("Dlg_Settings_NotAnApplicationId");
            MicrosoftError.Visibility = Visibility.Visible;
            MicrosoftClientIdBox.Focus(FocusState.Programmatic);
            return;
        }
        _settings.GoogleApiKey = GoogleApiKeyBox.Password.Trim();
        _settings.GoogleClientId = GoogleClientIdBox.Text.Trim();
        _settings.GoogleClientSecret = GoogleClientSecretBox.Password.Trim();
        _settings.MicrosoftClientId = Settings.CanonicalId(microsoftId);
        _settings.ParallelDownloads = ParallelBox.SelectedIndex >= 0 ? ParallelBox.SelectedIndex + 1 : 4;
        string language = LanguageBox.SelectedIndex >= 0 ? _languages[LanguageBox.SelectedIndex] : "";
        // Only a choice that changes the language CloudLink speaks needs a new start; "Same as Windows" and
        // the Windows language itself are the same thing.
        bool languageChanged = L.Pick(language).Name != L.Culture.Name;
        _settings.Language = language;
        _settings.Save();
        // The texts are read once, when CloudLink starts.
        if (languageChanged) Native.Inform(WindowPlacement.Handle(this), L.T("Dlg_Settings_LanguageRestart"));
        Close();
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Whether a key belongs to the focused control: a button presses itself, an open list takes Enter and Esc.</summary>
    bool FocusTakesKey(bool escape) => FocusManager.GetFocusedElement(Root.XamlRoot) switch
    {
        ComboBoxItem => true,
        ComboBox box => !escape || box.IsDropDownOpen,
        ButtonBase or Hyperlink => !escape,
        _ => false,
    };

    // Esc is WPF's IsCancel (Cancel), Enter its IsDefault (Save).
    void Escape_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (FocusTakesKey(escape: true)) return;
        args.Handled = true;
        Close();
    }

    void Enter_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (FocusTakesKey(escape: false)) return;
        args.Handled = true;
        Save_Click(SaveButton, new RoutedEventArgs());
    }

    void OpenGuide_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(Links.Guide("google-drive")) { UseShellExecute = true });

    void OpenEntra_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade") { UseShellExecute = true });

    void OpenRegistrationGuide_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://github.com/lukasz-gratkowski/cloud-link/blob/main/docs/APP-REGISTRATION.md#creating-a-registration") { UseShellExecute = true });

    void OpenGoogleConsole_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://console.cloud.google.com/apis/library/drive.googleapis.com") { UseShellExecute = true });
}
