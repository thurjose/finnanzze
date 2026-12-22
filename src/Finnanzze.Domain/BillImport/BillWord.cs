namespace Finnanzze.Domain.BillImport;

/// <summary>
/// A word of a bill as a PDF reader sees it: its text and where it sits on the page. The domain reads these, not the
/// PDF, so the rules of the layout are tested without any PDF and the library stays in the API (D-116).
/// </summary>
/// <param name="Page">The page, from 1.</param>
/// <param name="Left">Distance in points from the left edge to the start of the word.</param>
/// <param name="Right">Distance in points from the left edge to the end of the word.</param>
/// <param name="Bottom">Distance in points from the bottom edge to the baseline, as PDF counts it.</param>
/// <param name="Text">The word, as printed.</param>
public sealed record BillWord(int Page, double Left, double Right, double Bottom, string Text);
