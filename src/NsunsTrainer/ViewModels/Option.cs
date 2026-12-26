using CommunityToolkit.Mvvm.ComponentModel;

namespace NsunsTrainer.ViewModels;

public partial class Option : ObservableObject
{
    [ObservableProperty] private string _label = "";
}