using System.Globalization;

namespace NsunsTrainer.ViewModels;

public partial class PatchItem
{
    private static readonly double[] Factors = { 2, 5, 10, 100, 1000 };

    private double[] AllFactors => Factors.Append(IsExp ? 100000d : 1000000000d).ToArray();

    public string[] Choices => Factors
        .Select(f => "×" + f.ToString(CultureInfo.InvariantCulture))
        .Append(IsExp ? "Max" : "Instant kill")
        .ToArray();

    public int Choice
    {
        get => double.TryParse(MultiplierText, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            ? Array.IndexOf(AllFactors, value)
            : -1;
        set
        {
            if (value < 0 || value >= AllFactors.Length) return;
            MultiplierText = AllFactors[value].ToString(CultureInfo.InvariantCulture);
        }
    }

    public void NormalizeChoice()
    {
        if (Choice < 0) Choice = 0;
    }
}