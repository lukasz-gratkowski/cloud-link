using System.Diagnostics;
using System.IO;
using System.Windows;
using CloudLink.Core;

namespace CloudLink;

public partial class SettingsWindow : Window
{
    readonly Settings _settings;

    public SettingsWindow(Settings settings, string? reason)
    {
        InitializeComponent();
        _settings = settings;
        if (reason is not null)
        {
            ReasonText.Text = reason;
            ReasonCard.Visibility = Visibility.Visible;
        }
        VersionText.Text = "CloudLink " + AppInfo.Display;
        MaxHeight = SystemParameters.WorkArea.Height - 24;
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
        ParallelBox.ItemsSource = Enumerable.Range(1, 8).ToList();
        ParallelBox.SelectedItem = Math.Clamp(settings.ParallelDownloads, 1, 8);
        // Language names in their own language, as Windows lists them.
        var languages = new List<LanguageChoice> { new("", L.T("Dlg_Settings_LanguageWindows")), new("en", "English"), new("pl", "Polski") };
        LanguageBox.ItemsSource = languages;
        LanguageBox.SelectedItem = languages.FirstOrDefault(x => x.Code == settings.Language) ?? languages[0];
    }

    sealed record LanguageChoice(string Code, string Name)
    {
        public override string ToString() => Name;
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        string microsoftId = MicrosoftClientIdBox.Text.Trim();
        if (microsoftId.Length > 0 && !Guid.TryParse(microsoftId, out _))
        {
            MicrosoftError.Text = L.T("Dlg_Settings_NotAnApplicationId");
            MicrosoftError.Visibility = Visibility.Visible;
            MicrosoftClientIdBox.Focus();
            return;
        }
        _settings.GoogleApiKey = GoogleApiKeyBox.Password.Trim();
        _settings.GoogleClientId = GoogleClientIdBox.Text.Trim();
        _settings.GoogleClientSecret = GoogleClientSecretBox.Password.Trim();
        _settings.MicrosoftClientId = Settings.CanonicalId(microsoftId);
        _settings.ParallelDownloads = ParallelBox.SelectedItem is int n ? n : 4;
        string language = (LanguageBox.SelectedItem as LanguageChoice)?.Code ?? "";
        // Only a choice that changes the language CloudLink speaks needs a new start; "Same as Windows" and
        // the Windows language itself are the same thing.
        bool languageChanged = L.Pick(language).Name != L.Culture.Name;
        _settings.Language = language;
        _settings.Save();
        // The texts are read once, when CloudLink starts.
        if (languageChanged)
            MessageBox.Show(this, L.T("Dlg_Settings_LanguageRestart"), "CloudLink", MessageBoxButton.OK, MessageBoxImage.Information);
        DialogResult = true;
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
