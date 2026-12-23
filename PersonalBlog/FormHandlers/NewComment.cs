namespace PersonalBlog.FormHandlers;

/// <summary>
/// The comment created from a submission of the comment form (see <see cref="CommentFormHandler"/>), the properties
/// match the member codes of the "Comment" class.
/// </summary>
public class NewComment
{
  public int Post { get; set; }
  public string? Name { get; set; }
  public string? Text { get; set; }
  public bool IsPublished { get; set; }
}
