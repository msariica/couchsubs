// SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel;
using System.IO;
using CouchSubs.App.Theme;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using CouchSubs.Core;
using CouchSubs.Core.Dubbing;
using CouchSubs.Shell;

namespace CouchSubs.App.Views;

/// <summary>Ayarlardaki Türkçe dublaj bölümü (Mac: DubbingCard.swift). Ses motoru pakette yoksa görünmez.</summary>
public partial class DubbingCard : UserControl
{
    private AppController? controller;
    private bool loading;
    private bool subscribed;

    public DubbingCard()
    {
        InitializeComponent();
        // Kesme işaretli metinler XAML biçimlendirme uzantısına yazılamıyor.
        SetupHint.Text = Localizer.Current["In the game's audio settings, turn the dialogue (voice) volume down; keep music and effects. If the game can show speaker names in subtitles, turn them on: every character then speaks with its own voice."];
        Credits.Text = Localizer.Current["Voices: Pocket TTS Turkish (wite-tech, CC BY 4.0) with Kyutai's pocket-tts. The voices are synthetic, not real people."];
        // Ayarlardaki bölümler değişince kart görsel ağaçtan çıkıp yeniden girer; abonelik buna göre açılıp kapanır.
        Loaded += (_, _) => Subscribe();
        Unloaded += (_, _) =>
        {
            if (controller is not null && subscribed) controller.PropertyChanged -= OnChanged;
            subscribed = false;
        };
    }

    private void Subscribe()
    {
        if (controller is null || subscribed) return;
        controller.PropertyChanged += OnChanged;
        subscribed = true;
        Refresh();
    }

    internal void Attach(AppController attached)
    {
        controller = attached;
        Visibility = attached.DubbingAvailable ? Visibility.Visible : Visibility.Collapsed;
        // Abonelik yalnız Loaded'da: Dublaj sekmesi hiç açılmazsa Unloaded gelmez, burada abone olunursa kapanan Ayarlar
        // sayfasının kartı yaşamaya ve düğmelerini yeniden işaretlemeye devam ediyordu (#1298).
        if (IsLoaded) Subscribe();
        else Refresh();
    }

    private static string Label(DubbingVoice voice) => Localizer.Current[voice switch
    {
        DubbingVoice.Female1 => "Woman 1 (bright)",
        DubbingVoice.Female2 => "Woman 2 (warm)",
        DubbingVoice.Female3 => "Woman 3 (confident)",
        DubbingVoice.Male1 => "Man 1 (calm, deep)",
        DubbingVoice.Male2 => "Man 2 (energetic)",
        _ => "Man 3 (crisp)",
    }];

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AppController.Settings) or nameof(AppController.DubbingInstalled)
            or nameof(AppController.DubbingDownloading) or nameof(AppController.DubbingProgress) or nameof(AppController.DubbingError))
            Refresh();
    }

    private void Refresh()
    {
        if (controller is null) return;
        loading = true;
        var settings = controller.Settings.Dubbing;
        Enabled.IsChecked = settings.Enabled;
        EnginePanel.Visibility = controller.FastDubbingAvailable ? Visibility.Visible : Visibility.Collapsed;
        var fast = controller.FastDubbingAvailable && settings.Engine == DubbingEngine.Fast;
        (fast ? FastEngine : NaturalEngine).IsChecked = true;
        EngineHint.Text = Localizer.Current[fast
            ? "Windows' own Turkish voice: speaks at once, nothing to download. Sounds more mechanical."
            : "Natural voices, downloaded once. Each line takes a moment to prepare, so the voice can come a little after the subtitle."];
        Credits.Visibility = fast ? Visibility.Collapsed : Visibility.Visible;
        Options.Visibility = settings.Enabled ? Visibility.Visible : Visibility.Collapsed;
        DownloadPanel.Visibility = controller.DubbingInstalled ? Visibility.Collapsed : Visibility.Visible;
        ReadyPanel.Visibility = controller.DubbingInstalled ? Visibility.Visible : Visibility.Collapsed;
        DownloadButton.IsEnabled = !controller.DubbingDownloading;
        Progress.Visibility = ProgressText.Visibility = controller.DubbingDownloading ? Visibility.Visible : Visibility.Collapsed;
        Progress.Value = controller.DubbingProgress;
        ProgressText.Text = Localizer.Current["Downloading voices… %lld%%"]
            .Replace("%lld", ((int)(controller.DubbingProgress * 100)).ToString()).Replace("%%", "%");
        (settings.Output == DubbingOutput.Tv ? OnTv : OnComputer).IsChecked = true;
        (settings.Cast.UnknownGender == VoiceGender.Female ? UnknownFemale : UnknownMale).IsChecked = true;
        VoiceClonePanel.Visibility = !fast && controller.DubbingInstalled ? Visibility.Visible : Visibility.Collapsed;
        Error.Text = controller.DubbingError ?? "";
        Error.Visibility = controller.DubbingError is null ? Visibility.Collapsed : Visibility.Visible;
        BuildVoices(settings.Cast);
        BuildClonedVoices(settings.Cast);
        loading = false;
    }

    private void BuildClonedVoices(VoiceCast cast)
    {
        ClonedVoiceRows.Children.Clear();
        foreach (var name in cast.ClonedVoices.Keys.Order(StringComparer.Ordinal))
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = Sp.T("0", "xs", "0", "0") };
            var description = name switch
            {
                VoiceCast.NarratorRole => "İsimsiz altyazılar",
                VoiceCast.PartnerRole => "İkinci konuşmacı",
                _ => name,
            };
            row.Children.Add(new TextBlock
            {
                Text = description, Width = 145, TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
            });
            var listen = new Button { Content = "Dinle", Margin = Sp.T("0", "0", "xs", "0") };
            listen.Click += async (_, _) =>
            {
                if (controller is not null) await controller.PreviewCharacterVoiceAsync(name);
            };
            row.Children.Add(listen);
            var remove = new Button { Content = "Eşlemeyi kaldır" };
            remove.Click += (_, _) => controller?.RemoveCharacterVoice(name);
            row.Children.Add(remove);
            ClonedVoiceRows.Children.Add(row);
        }
    }

    private void OnCloneRoleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CloneCharacterName is null || CloneRole?.SelectedItem is not ComboBoxItem { Tag: string role }) return;
        CloneCharacterName.IsEnabled = role == "character";
    }

    private void OnImportClone(object sender, RoutedEventArgs e)
    {
        if (controller is null || CloneRole.SelectedItem is not ComboBoxItem { Tag: string role }) return;
        var name = role == "character" ? CloneCharacterName.Text.Trim() : role;
        if (name.Length is < 1 or > 64)
        {
            Error.Text = "Önce 1–64 karakterlik konuşmacı adı gir.";
            Error.Visibility = Visibility.Visible;
            return;
        }
        var picker = new OpenFileDialog
        {
            Title = $"{name} için oyun sesi seç (4–15 saniye)",
            Filter = "WAV ses dosyaları (*.wav)|*.wav",
            CheckFileExists = true,
            Multiselect = false,
        };
        if (picker.ShowDialog() != true) return;
        try
        {
            controller.ImportCharacterVoice(name, picker.FileName);
            Error.Visibility = Visibility.Collapsed;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Error.Text = error.Message;
            Error.Visibility = Visibility.Visible;
        }
    }

    private void BuildVoices(VoiceCast cast)
    {
        Voices.Children.Clear();
        Voices.Children.Add(VoiceRow(Localizer.Current["Narrator and unnamed lines"], cast.Narrator,
            voice => Update(s => s with { Dubbing = s.Dubbing with { Cast = WithRoles(s.Dubbing.Cast, narrator: voice) } })));
        Voices.Children.Add(VoiceRow(Localizer.Current["Second speaker in dialogue"], cast.Partner,
            voice => Update(s => s with { Dubbing = s.Dubbing with { Cast = WithRoles(s.Dubbing.Cast, partner: voice) } })));
        if (cast.Assignments.Count == 0) return;
        Voices.Children.Add(new TextBlock { Text = Localizer.Current["Characters"], FontWeight = FontWeights.SemiBold, Margin = Sp.T("0", "s", "0", "xxs") });
        foreach (var name in cast.Assignments.Keys.Order(StringComparer.Ordinal))
            Voices.Children.Add(VoiceRow(DisplayName(name), cast.Assignments[name], voice => controller?.AssignVoice(voice, name)));
    }

    private static VoiceCast WithRoles(VoiceCast cast, DubbingVoice? narrator = null, DubbingVoice? partner = null)
    {
        var copy = cast.Copy();
        if (narrator is { } n) copy.Narrator = n;
        if (partner is { } p) copy.Partner = p;
        return copy;
    }

    /// <summary>"OLD MAN" → "Old Man"</summary>
    private static string DisplayName(string name) =>
        string.Join(' ', name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    private void OnEngine(object sender, RoutedEventArgs e)
    {
        if (loading || sender is not RadioButton { Tag: string tag }) return;
        var engine = Enum.Parse<DubbingEngine>(tag);
        Update(s => s with { Dubbing = s.Dubbing with { Engine = engine } });
    }

    private Grid VoiceRow(string title, DubbingVoice selected, Action<DubbingVoice> choose)
    {
        var row = new Grid { Margin = Sp.T("0", "0", "0", "xs") };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var label = new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = Sp.T("0", "0", "s", "0") };
        var picker = new ComboBox { Margin = Sp.T("0", "0", "xs", "0"), MinWidth = 0 };
        foreach (var voice in DubbingVoices.All)
            picker.Items.Add(new ComboBoxItem { Content = Label(voice), Tag = voice, IsSelected = voice == selected });
        picker.SelectionChanged += (_, _) =>
        {
            if (!loading && picker.SelectedItem is ComboBoxItem { Tag: DubbingVoice voice }) choose(voice);
        };
        var listen = new Button { Content = Localizer.Current["Listen"] };
        listen.Click += async (_, _) =>
        {
            if (controller is not null && picker.SelectedItem is ComboBoxItem { Tag: DubbingVoice voice }) await controller.PreviewVoiceAsync(voice);
        };
        Grid.SetColumn(picker, 1);
        Grid.SetColumn(listen, 2);
        row.Children.Add(label);
        row.Children.Add(picker);
        row.Children.Add(listen);
        return row;
    }

    private void Update(Func<UserSettings, UserSettings> change)
    {
        if (!loading && controller is not null) controller.Settings = change(controller.Settings);
    }

    private void OnEnabled(object sender, RoutedEventArgs e) =>
        Update(s => s with { Dubbing = s.Dubbing with { Enabled = Enabled.IsChecked == true } });

    /// <summary>"Tanınmayan karakterlerin sesi": anlatıcı ve ikinci ses de bu cinsiyete geçer (VoiceCast.SetUnknownGender).</summary>
    private void OnUnknownGender(object sender, RoutedEventArgs e)
    {
        if (loading || sender is not RadioButton { Tag: string tag }) return;
        var gender = Enum.Parse<VoiceGender>(tag);
        Update(s =>
        {
            var cast = s.Dubbing.Cast.Copy();
            cast.SetUnknownGender(gender);
            return s with { Dubbing = s.Dubbing with { Cast = cast } };
        });
    }

    private void OnOutput(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag }) Update(s => s with { Dubbing = s.Dubbing with { Output = Enum.Parse<DubbingOutput>(tag) } });
    }

    private async void OnDownload(object sender, RoutedEventArgs e)
    {
        if (controller is not null) await controller.DownloadDubbingAsync();
    }
}
