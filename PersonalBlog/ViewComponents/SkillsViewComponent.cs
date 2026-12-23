using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using PersonalBlog.ViewModels;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace PersonalBlog.ViewComponents;

/// <summary>
/// Shows the published skills ordered by their positions. The skills aren't related to the home page, so they are
/// loaded here, with the object service (the template of the page gets only the page and its related objects).
/// </summary>
/// <remarks>
/// The skills are ordered in memory rather than with the "Position" sort of the service: EF Core sorts the numbers in
/// SQLite with a collation that parses them in the current culture, which fails for the Ukrainian one (its decimal
/// separator is a comma), see https://github.com/dotnet/efcore/issues/37432. There are only a few skills anyway.
/// </remarks>
public class SkillsViewComponent(ObjectService objectService) : ViewComponent
{
  public async Task<IViewComponentResult> InvokeAsync()
  {
    IEnumerable<SkillViewModel> skills = await objectService.GetAllAsync<SkillViewModel>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Skill" } },
        IsPublished = new BooleanFilter { Equals = true }
      },
      cancellationToken: this.HttpContext.RequestAborted
    );

    return this.View(skills.OrderBy(s => s.Position));
  }
}
