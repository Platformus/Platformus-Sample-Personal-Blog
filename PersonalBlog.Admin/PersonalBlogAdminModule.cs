using PersonalBlog.Admin.HomePageWidgets;
using Platformus.Core.Admin;
using Platformus.Core.Admin.HomePageWidgets;

namespace PersonalBlog.Admin;

/// <summary>
/// Module of the sample in the admin panel: the Blog dropdown and the widgets of the home page, without the pages of
/// its own. The dropdown is only declared here to have the icon and the position, the classes of the blog (the posts,
/// the categories, the tags, and the comments) put their items into it, as their group is its code (see
/// ContentSeeder.cs).
/// </summary>
public class PersonalBlogAdminModule : PlatformusAdminModule
{
  /// <inheritdoc/>
  public override IEnumerable<HomePageWidget> HomePageWidgets => [
    // The latest messages sent with the contact form of the site are the first widget, the latest comments to the posts
    // (the objects of the Comment class) are next to them.
    new HomePageWidget { Type = typeof(MessagesWidget), Position = 100 },
    new HomePageWidget { Type = typeof(CommentsWidget), Position = 200 }
  ];

  /// <inheritdoc/>
  public override Task<IEnumerable<NavElement>> GetNavAsync(IServiceProvider services)
  {
    return Task.FromResult<IEnumerable<NavElement>>([
      new NavItem { Code = "Blog", Icon = "pen", Label = "Blog", Position = 150, Items = [] }
    ]);
  }
}
