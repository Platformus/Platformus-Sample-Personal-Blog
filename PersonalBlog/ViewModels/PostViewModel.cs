namespace PersonalBlog.ViewModels;

/// <summary>
/// A post, the model of the template of the "Post" class.
/// </summary>
public class PostViewModel
{
  public int Id { get; set; }
  public CategoryViewModel? Category { get; set; }
  public IEnumerable<TagViewModel>? Tags { get; set; }
  public string? Title { get; set; }
  public string? Preview { get; set; }
  public string? Content { get; set; }
  public DateTime? PublicationDate { get; set; }
}
