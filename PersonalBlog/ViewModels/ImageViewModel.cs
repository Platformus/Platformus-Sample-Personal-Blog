namespace PersonalBlog.ViewModels;

/// <summary>
/// Image of an object, rendered by the image tag helper of Platformus (e.g. <c>&lt;img image="@Model.Photo" /&gt;</c>).
/// </summary>
public class ImageViewModel
{
  public string? Id { get; set; }
  public string? Name { get; set; }
  public string? ContentType { get; set; }
  public string? Alt { get; set; }
}
