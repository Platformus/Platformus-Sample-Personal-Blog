namespace PersonalBlog.ViewModels;

/// <summary>
/// The home page (the only page of the site), the model of the template of the "HomePage" class. Platformus maps the
/// object to it by the member codes: the localizable values are in the culture of the page, the related objects (the
/// sections and the projects) are loaded and mapped to their models too, in their order.
/// </summary>
public class HomePageViewModel
{
  public string? Title { get; set; }
  public string? MetaDescription { get; set; }
  public string? FullName { get; set; }
  public string? Position { get; set; }
  public string? Introduction { get; set; }
  public ImageViewModel? Photo { get; set; }
  public List<SectionViewModel> Sections { get; set; } = [];
  public List<ProjectViewModel> Projects { get; set; } = [];
}
