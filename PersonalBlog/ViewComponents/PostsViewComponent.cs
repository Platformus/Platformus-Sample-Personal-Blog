using System.Globalization;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using PersonalBlog.ViewModels;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace PersonalBlog.ViewComponents;

/// <summary>
/// Shows a page of the published posts, the newest first, and the categories to filter them by. The posts can be
/// filtered by a tag too (its links are on the posts). The page, the category, and the tag are in the query string
/// (e.g. "/en/blog?category=5&amp;tag=12&amp;page=2"), the cached pages vary by it. An unknown tag is ignored.
/// </summary>
public class PostsViewComponent(ObjectService objectService) : ViewComponent
{
  public const int PageSize = 6;

  public async Task<IViewComponentResult> InvokeAsync()
  {
    int? categoryId = int.TryParse(this.Request.Query["category"], NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : null;
    int? tagId = int.TryParse(this.Request.Query["tag"], NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : null;
    int page = int.TryParse(this.Request.Query["page"], NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0 ? number : 1;
    TagViewModel? tag = tagId == null ? null : await this.GetTagAsync((int)tagId);
    Dictionary<string, IFilter> members = [];

    if (categoryId != null)
      members["Category"] = new IntegerFilter { Equals = categoryId };

    if (tag != null)
      members["Tags"] = new IntegerFilter { Equals = tag.Id };

    ObjectFilter filter = new ObjectFilter {
      Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
      IsPublished = new BooleanFilter { Equals = true },
      Members = members.Count == 0 ? null : members
    };

    int count = await objectService.CountAsync(filter, cancellationToken: this.HttpContext.RequestAborted);
    IEnumerable<CategoryViewModel> categories = await objectService.GetAllAsync<CategoryViewModel>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Category" } },
        IsPublished = new BooleanFilter { Equals = true }
      },
      cancellationToken: this.HttpContext.RequestAborted
    );

    IEnumerable<PostPreviewViewModel> posts = await objectService.GetAllAsync<PostPreviewViewModel>(
      filter,
      sort: "-PublicationDate",
      offset: (page - 1) * PageSize,
      limit: PageSize,
      cancellationToken: this.HttpContext.RequestAborted
    );

    return this.View(new PostsViewModel {
      Posts = posts,
      Categories = categories,
      CategoryId = categoryId,
      Tag = tag,
      Page = page,
      PageCount = (count + PageSize - 1) / PageSize
    });
  }

  // Returns the published tag (its name is shown on the blog page), or null if there is no such one.
  private async Task<TagViewModel?> GetTagAsync(int id)
  {
    IEnumerable<TagViewModel> tags = await objectService.GetAllAsync<TagViewModel>(
      new ObjectFilter {
        Id = new IntegerFilter { Equals = id },
        Class = new ClassFilter { Code = new StringFilter { Equals = "Tag" } },
        IsPublished = new BooleanFilter { Equals = true }
      },
      cancellationToken: this.HttpContext.RequestAborted
    );

    return tags.FirstOrDefault();
  }
}
