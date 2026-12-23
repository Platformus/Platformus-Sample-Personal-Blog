namespace PersonalBlog.ViewModels;

/// <summary>
/// A category of the posts, shown as a badge of its color (a Bootstrap theme color, e.g. "Primary" or "Warning").
/// </summary>
public class CategoryViewModel
{
  public int Id { get; set; }
  public string? Name { get; set; }
  public string? Color { get; set; }
}
