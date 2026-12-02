using System;
using System.Globalization;

internal static partial class SaveNameLayout
{
    public static void DrawRegionChartTicks(Total2 chart, float min, float max)
    {
        chart.MakeShkalsByMyslef(min, max);
        if (!ChineseVoting()) return;

        float step = (max - min) / 3f;
        if (float.IsNaN(step) || float.IsInfinity(step) || step < 0f) return;
        // Small ranges need distinct ticks. Retain the native precision for sub-micro units.
        if (step > 0f && step < .000001f) return;
        int digits = step >= 100f ? 0 : step == 0f || step >= 1f ? 1 :
            Math.Min(6, Math.Max(1, (int)Math.Ceiling(-Math.Log10(step))));
        string format = digits == 0 ? "0" : "0." + new string('#', digits);
        for (int i = 0; i < 4; i++) {
            float value = i == 0 ? min : i == 1 ? min + step : i == 2 ? max - step : max;
            chart.left[i].text = value.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
