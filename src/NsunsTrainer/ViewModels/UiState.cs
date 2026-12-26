using System.ComponentModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace NsunsTrainer.ViewModels;

public partial class UiState : ObservableObject
{
    private static readonly string LanguageFile = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NSUNS Trainer", "language.txt");

    private readonly MainViewModel _main;
    private readonly DispatcherTimer _expire = new() { Interval = TimeSpan.FromSeconds(8) };
    private string _last = "";

    [ObservableProperty] private bool _isEnglish = true;

    public Option[] AmountModes { get; } = { new(), new() };

    private void UpdateModes()
    {
        AmountModes[0].Label = IsEnglish ? "Unlimited" : "Tak terbatas";
        AmountModes[1].Label = IsEnglish ? "Custom" : "Isi sendiri";
    }

    public UiState(MainViewModel main)
    {
        _main = main;
        try { IsEnglish = !System.IO.File.Exists(LanguageFile) || System.IO.File.ReadAllText(LanguageFile).Trim() != "id"; }
        catch { }

        UpdateModes();
        _expire.Tick += (_, _) => { _expire.Stop(); _last = ""; OnPropertyChanged(nameof(Footer)); };
        main.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Footer));
        foreach (var row in main.Toggles.Cast<object>().Concat(main.ValueFeatures))
            if (row is INotifyPropertyChanged source)
                source.PropertyChanged += OnRowChanged;
    }

    public string Readout => string.Join("   ", _main.ValueFeatures.Select(f => $"{f.Title} {f.ValueText}"));
    public string Connected => IsEnglish ? "Connected" : "Terhubung";
    public string Disconnected => IsEnglish ? "Game not connected" : "Game belum terhubung";
    public string Placeholder => IsEnglish ? "New value" : "Nilai baru";

    public string Footer =>
        _main.HasMessage ? _main.Message
        : _main.HasVersionWarning ? _main.VersionWarning
        : _last.Length > 0 ? _last
        : IsEnglish ? "Press Enter to set a value. The switch locks it." : "Tekan Enter untuk mengisi nilai. Toggle untuk mengunci.";

    public void SetLanguage(bool english)
    {
        IsEnglish = english;
        UpdateModes();
        OnPropertyChanged(string.Empty);
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LanguageFile)!);
            System.IO.File.WriteAllText(LanguageFile, english ? "en" : "id");
        }
        catch { }
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "ValueText") OnPropertyChanged(nameof(Readout));
        if (e.PropertyName is not ("IsOn" or "ActionText" or "HotkeyStatus" or "MultiplierNote")) return;

        System.Windows.Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            string text = e.PropertyName switch
            {
                "HotkeyStatus" => sender is IToggleRow h && h.HotkeyStatus.StartsWith("Hotkey ") ? h.HotkeyStatus : "",
                "MultiplierNote" => (sender as PatchItem)?.MultiplierNote ?? "",
                _ => sender switch
                {
                    PatchItem p => $"{p.Title}: {p.StatusText}",
                    FeatureItem f => f.ActionText.Length > 0 ? $"{f.Title}: {f.ActionText}" : "",
                    InstantAwakeningItem i => $"{i.Title}: {i.StatusText}",
                    _ => ""
                }
            };
            if (text.Length == 0) return;

            _last = text;
            _expire.Stop();
            _expire.Start();
            OnPropertyChanged(nameof(Footer));
        }));
    }
}