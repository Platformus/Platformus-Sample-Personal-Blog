namespace PersonalBlog.ViewModels;

/// <summary>
/// A post in the lists (the latest posts and the blog page): everything except the content, so it isn't loaded.
/// </summary>
public class PostPreviewViewModel
{
  public string? Url { get; set; }
  public CategoryViewModel? Category { get; set; }
  public IEnumerable<TagViewModel>? Tags { get; set; }
  public string? Title { get; set; }
  public ImageViewModel? Cover { get; set; }
  public string? Preview { get; set; }
  public DateTime? PublicationDate { get; set; }
}
