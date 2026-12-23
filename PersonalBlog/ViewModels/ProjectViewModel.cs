namespace PersonalBlog.ViewModels;

/// <summary>
/// Project shown in the "projects" section of the home page.
/// </summary>
public class ProjectViewModel
{
  public string? Name { get; set; }
  public string? Description { get; set; }
  public ImageViewModel? Logo { get; set; }
  public string? Url { get; set; }
}
