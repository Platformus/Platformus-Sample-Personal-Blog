namespace PersonalBlog.ViewModels;

/// <summary>
/// Section of the home page. The anchor is the fragment of the URLs of the section (e.g. "#about" in the menu), the
/// "projects" section shows the projects, the "contacts" one has the feedback form, the style is one of the options of
/// the "Style" member: "Default", "Tinted", "Accent", or "Dark".
/// </summary>
public class SectionViewModel
{
  public string? Anchor { get; set; }
  public string? Title { get; set; }
  public string? Content { get; set; }
  public string? Style { get; set; }
}
