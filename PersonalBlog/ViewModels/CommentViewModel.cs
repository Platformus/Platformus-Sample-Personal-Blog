namespace PersonalBlog.ViewModels;

/// <summary>
/// A comment to a post ("Created" is the time it's added, in UTC; the views show it in the time zone of the site, see
/// WebsiteOptions.TimeZone).
/// </summary>
public class CommentViewModel
{
  public string? Name { get; set; }
  public string? Text { get; set; }
  public DateTime Created { get; set; }
}
