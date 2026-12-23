using System.Globalization;

namespace PersonalBlog;

/// <summary>
/// The helpers of the templates (imported with <c>@using static</c>): the texts that are the part of the design (the
/// content is localized in the admin panel), the dates, and the URLs of the pages in the current language.
/// </summary>
public static class ViewHelpers
{
  /// <summary>
  /// Returns the text in the current language: <c>@T("All posts", "Усі статті")</c>.
  /// </summary>
  public static string T(string en, string uk) => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "uk" ? uk : en;

  /// <summary>
  /// Formats a date as the day, the month, and the year (e.g. "16 November 2026" or "16 листопада 2026").
  /// </summary>
  public static string FormatDate(DateTime? date) => date?.ToString("d MMMM yyyy", CultureInfo.CurrentCulture) ?? string.Empty;

  /// <summary>
  /// Adds the current culture to the URL of a page (e.g. "/blog" becomes "/uk/blog"), as the URLs of the site start
  /// with the cultures.
  /// </summary>
  public static string LocalUrl(string? url) => "/" + CultureInfo.CurrentUICulture.TwoLetterISOLanguageName + (url == "/" ? string.Empty : url);
}
