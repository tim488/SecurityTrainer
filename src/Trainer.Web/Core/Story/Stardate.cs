using System.Globalization;

namespace Trainer.Web.Core.Story;

/// <summary>
/// Converts a date and time into a TNG-style stardate (flavour only).
/// Fan convention: 1000 units per year, 41000.0 at the start of 2364, and the
/// decimals are the fraction of the year that has passed. One unit is about 8.8 hours.
/// The real year is moved into the 24th century so that 2026 reads as 2370 (47xxx).
/// The story's stardates, and the sidebar, follow the clock through <see cref="Story(double)"/>.
/// </summary>
public static class Stardate
{
    /// <summary>Years added to the real year: 2026 + 344 = 2370.</summary>
    public const int YearOffset = 344;

    public static double From(DateTime time)
    {
        var startOfYear = new DateTime(time.Year, 1, 1, 0, 0, 0, time.Kind);
        var yearLength = startOfYear.AddYears(1) - startOfYear;
        var fraction = (time - startOfYear) / yearLength;
        return 1000 * (time.Year + YearOffset - 2323 + fraction);
    }

    /// <summary>One decimal, cut off rather than rounded, so 47999.97 never shows as 48000.0.</summary>
    public static string Format(DateTime time) =>
        (Math.Floor(From(time) * 10) / 10).ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>
    /// The stardate the story is written around: the captain's log of the first mission.
    /// Every stardate in the story is written against this one and moved by the same amount,
    /// so the first log reads as "now" and the others keep their distance before and after it.
    /// </summary>
    public const double StoryStart = 47321.4;

    /// <summary>When the app started. The story is anchored there, so its dates don't move while it runs.</summary>
    private static readonly DateTime AppStart = DateTime.Now;

    /// <summary>
    /// Moves a stardate written into the story so that <see cref="StoryStart"/> becomes the
    /// stardate at app start. A game played years from now then still matches the sidebar clock.
    /// </summary>
    public static string Story(double written) => Story(written, AppStart);

    public static string Story(double written, DateTime now)
    {
        // Whole tenths, so the decimals come out exactly as in the story.
        var shift = (long)Math.Floor(From(now) * 10) - (long)Math.Round(StoryStart * 10);
        var tenths = (long)Math.Round(written * 10) + shift;
        return (tenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
    }
}
