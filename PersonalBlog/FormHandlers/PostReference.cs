namespace PersonalBlog.FormHandlers;

/// <summary>
/// The post a comment is sent from (see <see cref="CommentFormHandler"/>): only its ID is read.
/// </summary>
public class PostReference
{
  public int Id { get; set; }
}
