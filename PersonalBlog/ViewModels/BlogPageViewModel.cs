namespace PersonalBlog.ViewModels;

/// <summary>
/// The blog page, the model of the template of the "BlogPage" class (the posts are loaded by the "Posts" view
/// component).
/// </summary>
public class BlogPageViewModel
{
  public string? Title { get; set; }
  public string? MetaDescription { get; set; }
}
