using System.Globalization;
using NsunsTrainer.Data;

namespace NsunsTrainer.ViewModels;

public partial class FeatureItem
{
    private int _mode;

    public bool IsCustom => _mode == 1;

    public int Mode
    {
        get => _mode;
        set
        {
            if (value < 0 || !SetProperty(ref _mode, value)) return;
            OnPropertyChanged(nameof(IsCustom));
            InputText = "";
            UseDefault();
            if (!IsCustom && IsFrozen) ApplyCommand.Execute(null);
        }
    }

    public void UseDefault()
    {
        if (!IsCustom && GameData.MaxInputs.TryGetValue(Label, out long max))
            InputText = max.ToString(CultureInfo.InvariantCulture);
    }
}