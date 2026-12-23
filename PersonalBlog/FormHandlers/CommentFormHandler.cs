using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Filters.Abstractions;
using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Services;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Website;

namespace PersonalBlog.FormHandlers;

/// <summary>
/// Saves the submissions of the comment form as the published comments of the post the form is sent from. The forms
/// pass only the values of their fields to the handlers, so the post is found by the URL of the page (the "_origin"
/// value of the request, e.g. "/uk/blog/lorem-ipsum#comment" is the post with the URL "/blog/lorem-ipsum").
/// To check the comments before they are shown, set <see cref="NewComment.IsPublished"/> to <c>false</c> and publish
/// them in the admin panel.
/// </summary>
public class CommentFormHandler(IHttpContextAccessor httpContextAccessor, ObjectService objectService, IOptions<RequestLocalizationOptions> localizationOptions) : IFormHandler
{
  public string Name => "Blog comment";

  public IEnumerable<FormHandlerParameter> Parameters => [];

  public IEnumerable<string> GetParameterErrors(string? parameters) => [];

  public async Task HandleAsync(FormSubmission submission, string? parameters, CancellationToken cancellationToken = default)
  {
    string? origin = httpContextAccessor.HttpContext?.Request.Form[WebsiteController.OriginKey];
    PostReference? post = origin == null ? null : (await objectService.GetAllAsync<PostReference>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
        Url = this.GetObjectUrl(origin),
        IsPublished = new BooleanFilter { Equals = true }
      },
      cancellationToken: cancellationToken
    )).FirstOrDefault();

    if (post == null)
      throw new ValidationException([new ValidationFailure("Text", "The post isn’t found.")]);

    await objectService.CreateAsync(
      new ObjectFilter { Class = new ClassFilter { Code = new StringFilter { Equals = "Comment" } } },
      new NewComment {
        Post = post.Id,
        Name = submission.Values.GetValueOrDefault("Name"),
        Text = submission.Values.GetValueOrDefault("Text"),
        IsPublished = true
      },
      cancellationToken: cancellationToken
    );
  }

  // Removes the query, the fragment, and the culture (the first segment, if it's a supported culture) from the URL of
  // the page.
  private string GetObjectUrl(string origin)
  {
    string path = origin.Split('?', '#')[0];
    string[] segments = path.Split('/', 3);
    bool startsWithCulture = segments.Length > 1 && (localizationOptions.Value.SupportedUICultures ?? []).Any(c => c.TwoLetterISOLanguageName == segments[1]);

    if (!startsWithCulture)
      return path;

    return segments.Length == 3 ? "/" + segments[2] : "/";
  }
}
