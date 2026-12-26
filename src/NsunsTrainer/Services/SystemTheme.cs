using System.Windows.Media;
using Microsoft.Win32;

namespace NsunsTrainer.Services;

public static class SystemTheme
{
    public static void Apply()
    {
        object? value = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1);
        bool dark = value is int light && light == 0;

        Set("BgBrush", dark ? 0x262624 : 0xFFFFFF);
        Set("SurfaceBrush", dark ? 0x30302E : 0xF5F4F1);
        Set("HoverBrush", dark ? 0x3A3A37 : 0xF0EFEC);
        Set("TextBrush", dark ? 0xF5F4EF : 0x1F1E1D);
        Set("MutedBrush", dark ? 0xA6A39A : 0x73726C);
        Set("TrackBrush", dark ? 0x55534D : 0xD8D6CF);
    }

    private static void Set(string key, int rgb) =>
        System.Windows.Application.Current.Resources[key] =
            new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
}