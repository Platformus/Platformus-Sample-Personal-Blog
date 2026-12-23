namespace PersonalBlog.ViewModels;

/// <summary>
/// The page the visitor sees after sending a message, the model of the template of the "MessageSentPage" class.
/// </summary>
public class MessageSentPageViewModel
{
  public string? Title { get; set; }
  public string? MetaDescription { get; set; }
  public string? Text { get; set; }
  public string? ButtonText { get; set; }
}
