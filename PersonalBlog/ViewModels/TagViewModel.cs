namespace PersonalBlog.ViewModels;

/// <summary>
/// A tag of the posts, shown with "#" (e.g. "#dotnet") as the link to the blog page filtered by it.
/// </summary>
public class TagViewModel
{
  public int Id { get; set; }
  public string? Name { get; set; }
}
