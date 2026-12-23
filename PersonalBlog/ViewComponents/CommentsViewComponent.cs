using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using PersonalBlog.ViewModels;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace PersonalBlog.ViewComponents;

/// <summary>
/// Shows the published comments to a post (the ones that refer to it), the oldest first.
/// </summary>
public class CommentsViewComponent(ObjectService objectService) : ViewComponent
{
  public async Task<IViewComponentResult> InvokeAsync(int postId)
  {
    IEnumerable<CommentViewModel> comments = await objectService.GetAllAsync<CommentViewModel>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Comment" } },
        IsPublished = new BooleanFilter { Equals = true },
        Members = new Dictionary<string, IFilter> { ["Post"] = new IntegerFilter { Equals = postId } }
      },
      sort: "Created",
      cancellationToken: this.HttpContext.RequestAborted
    );

    return this.View(comments.ToList());
  }
}
