namespace PersonalBlog.ViewModels;

/// <summary>
/// A page of the posts of the blog page, filtered by the category and the tag if they are selected.
/// </summary>
public class PostsViewModel
{
  public required IEnumerable<PostPreviewViewModel> Posts { get; init; }
  public required IEnumerable<CategoryViewModel> Categories { get; init; }
  public int? CategoryId { get; init; }
  public TagViewModel? Tag { get; init; }
  public int Page { get; init; }
  public int PageCount { get; init; }
}
