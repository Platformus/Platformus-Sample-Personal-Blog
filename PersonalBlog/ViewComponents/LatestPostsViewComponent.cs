using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using PersonalBlog.ViewModels;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace PersonalBlog.ViewComponents;

/// <summary>
/// Shows the three latest published posts (on the home page).
/// </summary>
public class LatestPostsViewComponent(ObjectService objectService) : ViewComponent
{
  public async Task<IViewComponentResult> InvokeAsync()
  {
    IEnumerable<PostPreviewViewModel> posts = await objectService.GetAllAsync<PostPreviewViewModel>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
        IsPublished = new BooleanFilter { Equals = true }
      },
      sort: "-PublicationDate",
      limit: 3,
      cancellationToken: this.HttpContext.RequestAborted
    );

    return this.View(posts);
  }
}
