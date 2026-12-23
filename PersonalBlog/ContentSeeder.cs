using System.Text.Json;
using Magicalizer.Filters.Abstractions;
using Microsoft.EntityFrameworkCore;
using PersonalBlog.FormHandlers;
using Platformus.Content.Data.Entities;
using Platformus.Content.Domain.Services;
using Platformus.Content.Domain.Services.FormSubmissions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Data.Entities;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions;

namespace PersonalBlog;

/// <summary>
/// Creates the content of the site on the first start (if there are no classes yet): the Ukrainian culture, the
/// classes, the home page with its sections and projects, the skills, the blog (the categories, the tags, the posts
/// with the comments, and the blog page), the "message sent" page, the main menu, the feedback form that saves the
/// messages, and the comment form. Everything can be changed in the admin panel then.
/// </summary>
public class ContentSeeder
{
  private readonly DbContext dbContext;
  private readonly ClassCache classCache;
  private readonly ObjectService objectService;
  private readonly IFileService fileService;

  public ContentSeeder(DbContext dbContext, ClassCache classCache, ObjectService objectService, IFileService fileService)
  {
    this.dbContext = dbContext;
    this.classCache = classCache;
    this.objectService = objectService;
    this.fileService = fileService;
  }

  public async Task SeedAsync(CancellationToken cancellationToken = default)
  {
    if (await this.dbContext.Set<Class>().AnyAsync(cancellationToken)) return;

    await this.dbContext.InTransactionAsync(async () => {
      await this.CreateCulturesAsync(cancellationToken);
      await this.CreateClassesAsync(cancellationToken);

      List<int> sectionIds = await this.CreateSectionsAsync(cancellationToken);
      List<int> projectIds = await this.CreateProjectsAsync(cancellationToken);

      await this.CreateSkillsAsync(cancellationToken);
      await this.CreateHomePageAsync(sectionIds, projectIds, cancellationToken);
      List<int> categoryIds = await this.CreateCategoriesAsync(cancellationToken);
      List<int> tagIds = await this.CreateTagsAsync(cancellationToken);

      await this.CreatePostsAsync(categoryIds, tagIds, cancellationToken);
      await this.CreateBlogPageAsync(cancellationToken);
      await this.CreateMessageSentPageAsync(cancellationToken);
      await this.CreateMenuAsync(cancellationToken);
      await this.CreateFeedbackFormAsync(cancellationToken);
      await this.CreateCommentFormAsync(cancellationToken);
    }, cancellationToken);
  }

  // English is created by Platformus, Ukrainian is added.
  private async Task CreateCulturesAsync(CancellationToken cancellationToken)
  {
    if (!await this.dbContext.Set<Culture>().AnyAsync(c => c.Id == "uk", cancellationToken))
      this.dbContext.Add(new Culture { Id = "uk", Name = "Українська" });

    await this.dbContext.SaveChangesAsync(cancellationToken);
  }

  // The home page is a singleton (the only object of its class) with the URL "/", rendered with "Views/HomePage.cshtml".
  // It refers to its sections and projects, so they are shown in the order set in the admin panel. The skills aren't
  // related to the home page, all of them are shown, ordered by their positions. The posts (rendered with
  // "Views/Post.cshtml") refer to their categories and tags, the comments refer to their posts.
  private async Task CreateClassesAsync(CancellationToken cancellationToken)
  {
    Class sectionClass = new Class {
      Name = "Section",
      PluralName = "Sections",
      Code = "Section",
      Slug = "sections",
      IsShownInMenu = true,
      Icon = "layout-text-window",
      Group = "Content",
      Position = 140,
      Members = [
        CreateMember("Anchor", "Anchor", MemberTypes.SingleLinePlainText, 1, isShownInList: true, parameters: Parameters(isRequired: true, maxLength: 32)),
        CreateMember("Title", "Title", MemberTypes.SingleLinePlainText, 2, isLocalizable: true, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("Content", "Content", MemberTypes.Html, 3, isLocalizable: true),
        CreateMember("Style", "Style", MemberTypes.Choice, 4, isShownInList: true, isFilterable: true, parameters: JsonSerializer.Serialize(new { IsRequired = true, Options = "Default\nTinted\nAccent\nDark" }))
      ]
    };

    Class projectClass = new Class {
      Name = "Project",
      PluralName = "Projects",
      Code = "Project",
      Slug = "projects",
      IsShownInMenu = true,
      Icon = "briefcase",
      Group = "Content",
      Position = 160,
      Members = [
        CreateMember("Name", "Name", MemberTypes.SingleLinePlainText, 1, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 64)),
        CreateMember("Description", "Description", MemberTypes.MultilinePlainText, 2, isLocalizable: true, parameters: Parameters(maxLength: 256)),
        CreateMember("Logo", "Logo", MemberTypes.Image, 3),
        CreateMember("Url", "URL", MemberTypes.SingleLinePlainText, 4, parameters: Parameters(maxLength: 256))
      ]
    };

    Class skillClass = new Class {
      Name = "Skill",
      PluralName = "Skills",
      Code = "Skill",
      Slug = "skills",
      IsShownInMenu = true,
      Icon = "stars",
      Group = "Content",
      Position = 150,
      Members = [
        CreateMember("Name", "Name", MemberTypes.SingleLinePlainText, 1, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 64)),
        CreateMember("Position", "Position", MemberTypes.IntegerNumber, 2, isShownInList: true, parameters: Parameters(isRequired: true))
      ]
    };

    // The colors are the Bootstrap theme colors of the badges ("Primary" is the brand green).
    Class categoryClass = new Class {
      Name = "Category",
      PluralName = "Categories",
      Code = "Category",
      Slug = "categories",
      IsShownInMenu = true,
      Icon = "circle-square",
      Group = "Blog",
      Position = 170,
      Members = [
        CreateMember("Name", "Name", MemberTypes.SingleLinePlainText, 1, isLocalizable: true, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 64)),
        CreateMember("Color", "Color", MemberTypes.Choice, 2, isShownInList: true, isFilterable: true, parameters: JsonSerializer.Serialize(new { IsRequired = true, Options = "Primary\nSecondary\nSuccess\nDanger\nWarning\nInfo\nDark" }))
      ]
    };

    // The names are shown with "#" (e.g. "#dotnet"), so they are single words.
    Class tagClass = new Class {
      Name = "Tag",
      PluralName = "Tags",
      Code = "Tag",
      Slug = "tags",
      IsShownInMenu = true,
      Icon = "tags",
      Group = "Blog",
      Position = 180,
      Members = [
        CreateMember("Name", "Name", MemberTypes.SingleLinePlainText, 1, isLocalizable: true, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 32))
      ]
    };

    this.dbContext.AddRange(sectionClass, projectClass, skillClass, categoryClass, tagClass);
    await this.dbContext.SaveChangesAsync(cancellationToken);

    Class postClass = new Class {
      Name = "Post",
      PluralName = "Posts",
      Code = "Post",
      Slug = "posts",
      IsShownInMenu = true,
      Icon = "journal-text",
      Group = "Blog",
      Position = 160,
      Members = [
        CreateMember("Url", "URL", MemberTypes.Url, 1, parameters: Parameters(isRequired: true)),
        CreateMember("Category", "Category", MemberTypes.Relation, 2, isShownInList: true, isFilterable: true, parameters: JsonSerializer.Serialize(new { IsRequired = true, Class = categoryClass.Id })),
        CreateMember("Tags", "Tags", MemberTypes.Relation, 3, isFilterable: true, parameters: JsonSerializer.Serialize(new { Class = tagClass.Id, IsMultiple = true })),
        CreateMember("Title", "Title", MemberTypes.SingleLinePlainText, 4, isLocalizable: true, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("Cover", "Cover", MemberTypes.Image, 5),
        CreateMember("Preview", "Preview", MemberTypes.MultilinePlainText, 6, isLocalizable: true, parameters: Parameters(isRequired: true, maxLength: 512)),
        CreateMember("Content", "Content", MemberTypes.Html, 7, isLocalizable: true),
        CreateMember("PublicationDate", "Publication date", MemberTypes.Date, 8, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true))
      ]
    };

    this.dbContext.Add(postClass);
    await this.dbContext.SaveChangesAsync(cancellationToken);

    // The comments are added by the visitors with the comment form (see CommentFormHandler).
    this.dbContext.Add(new Class {
      Name = "Comment",
      PluralName = "Comments",
      Code = "Comment",
      Slug = "comments",
      IsShownInMenu = true,
      Icon = "chat-left-text",
      Group = "Blog",
      Position = 190,
      Members = [
        CreateMember("Post", "Post", MemberTypes.Relation, 1, isShownInList: true, isFilterable: true, parameters: JsonSerializer.Serialize(new { IsRequired = true, Class = postClass.Id })),
        CreateMember("Name", "Name", MemberTypes.SingleLinePlainText, 2, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 64)),
        CreateMember("Text", "Text", MemberTypes.MultilinePlainText, 3, parameters: Parameters(isRequired: true, maxLength: 2000))
      ]
    });

    // The page with the list of the posts ("Views/BlogPage.cshtml").
    this.dbContext.Add(new Class {
      IsSingleton = true,
      Name = "Blog page",
      Code = "BlogPage",
      Slug = "blog-page",
      IsShownInMenu = true,
      Icon = "newspaper",
      Group = "Content",
      Position = 120,
      Members = [
        CreateMember("Url", "URL", MemberTypes.Url, 1, parameters: Parameters(isRequired: true)),
        CreateMember("Title", "Title", MemberTypes.SingleLinePlainText, 2, isLocalizable: true, isTitle: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("MetaDescription", "META description", MemberTypes.MultilinePlainText, 3, isLocalizable: true, parameters: Parameters(maxLength: 512))
      ]
    });

    this.dbContext.Add(new Class {
      IsSingleton = true,
      Name = "Home page",
      Code = "HomePage",
      Slug = "home-page",
      IsShownInMenu = true,
      Icon = "house",
      Group = "Content",
      Position = 110,
      Members = [
        CreateMember("Url", "URL", MemberTypes.Url, 1, parameters: Parameters(isRequired: true)),
        CreateMember("Title", "Title", MemberTypes.SingleLinePlainText, 2, isLocalizable: true, isTitle: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("MetaDescription", "META description", MemberTypes.MultilinePlainText, 3, isLocalizable: true, parameters: Parameters(maxLength: 512)),
        CreateMember("FullName", "Full name", MemberTypes.SingleLinePlainText, 4, isLocalizable: true, parameters: Parameters(isRequired: true, maxLength: 64)),
        CreateMember("Position", "Position", MemberTypes.SingleLinePlainText, 5, isLocalizable: true, parameters: Parameters(maxLength: 128)),
        CreateMember("Introduction", "Introduction", MemberTypes.MultilinePlainText, 6, isLocalizable: true, parameters: Parameters(maxLength: 512)),
        CreateMember("Photo", "Photo", MemberTypes.Image, 7),
        CreateMember("Sections", "Sections", MemberTypes.Relation, 8, parameters: JsonSerializer.Serialize(new { Class = sectionClass.Id, IsMultiple = true })),
        CreateMember("Projects", "Projects", MemberTypes.Relation, 9, parameters: JsonSerializer.Serialize(new { Class = projectClass.Id, IsMultiple = true }))
      ]
    });

    this.dbContext.Add(new Class {
      Name = "Message",
      PluralName = "Messages",
      Code = "Message",
      Slug = "messages",
      IsShownInMenu = true,
      Icon = "envelope",
      Position = 100,
      Members = [
        CreateMember("Name", "Name", MemberTypes.SingleLinePlainText, 1, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 64)),
        CreateMember("Email", "Email", MemberTypes.SingleLinePlainText, 2, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("Text", "Text", MemberTypes.MultilinePlainText, 3, parameters: Parameters(isRequired: true, maxLength: 4000))
      ]
    });

    // A regular page (rendered with "Views/Page.cshtml"), e.g. the one the visitor sees after sending a message.
    this.dbContext.Add(new Class {
      IsSingleton = true,
      Name = "Message sent page",
      Code = "MessageSentPage",
      Slug = "message-sent-page",
      IsShownInMenu = true,
      Icon = "send",
      Group = "Content",
      Position = 130,
      Members = [
        CreateMember("Url", "URL", MemberTypes.Url, 1, parameters: Parameters(isRequired: true)),
        CreateMember("Title", "Title", MemberTypes.SingleLinePlainText, 2, isLocalizable: true, isTitle: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("MetaDescription", "META description", MemberTypes.MultilinePlainText, 3, isLocalizable: true, parameters: Parameters(maxLength: 512)),
        CreateMember("Text", "Text", MemberTypes.MultilinePlainText, 4, isLocalizable: true, parameters: Parameters(maxLength: 512)),
        CreateMember("ButtonText", "Button text", MemberTypes.SingleLinePlainText, 5, isLocalizable: true, parameters: Parameters(isRequired: true, maxLength: 64))
      ]
    });

    await this.dbContext.SaveChangesAsync(cancellationToken);

    // The objects are created by the services, they must get the classes from the database, not the tracked ones.
    this.dbContext.ChangeTracker.Clear();
    await this.classCache.ClearAsync();
  }

  // The "about", "projects", and "blog" sections have no content of their own, the template shows the skills, the
  // projects, and the latest posts in them, and the social links are added to the "contacts" one.
  private async Task<List<int>> CreateSectionsAsync(CancellationToken cancellationToken)
  {
    return [
      await this.CreateSectionAsync("about", ("25+ years of experience", "25+ років досвіду"), (string.Empty, string.Empty), "Tinted", cancellationToken),
      await this.CreateSectionAsync("projects", ("My projects", "Мої проєкти"), (string.Empty, string.Empty), "Default", cancellationToken),
      await this.CreateSectionAsync("blog", ("My blog", "Мій блог"), (string.Empty, string.Empty), "Default", cancellationToken),
      await this.CreateSectionAsync(
        "contacts",
        ("My contacts", "Мої контакти"),
        (
          "<p>I’m available for a call on weekdays, 9 AM to 6 PM <a href=\"https://time.is/Kyiv\">Kyiv time</a>.</p>",
          "<p>Я на зв’язку в будні з 9:00 до 18:00 за <a href=\"https://time.is/uk/Kyiv\">київським часом</a>.</p>"
        ),
        "Default",
        cancellationToken
      )
    ];
  }

  private async Task<int> CreateSectionAsync(string anchor, (string En, string Uk) title, (string En, string Uk) content, string style, CancellationToken cancellationToken)
  {
    return await this.CreateObjectAsync("Section", new Dictionary<string, JsonElement> {
      ["Anchor"] = JsonSerializer.SerializeToElement(anchor),
      ["Title"] = Localized(title),
      ["Content"] = Localized(content),
      ["Style"] = JsonSerializer.SerializeToElement(style)
    }, cancellationToken);
  }

  private async Task<List<int>> CreateProjectsAsync(CancellationToken cancellationToken)
  {
    return [
      await this.CreateProjectAsync(
        "Tracy",
        ("No-code platform for building business process apps.", "No-code платформа для створення застосунків під бізнес-процеси."),
        "tracy.svg",
        "https://tra.cy/",
        cancellationToken
      ),
      await this.CreateProjectAsync(
        "Magicalizer",
        ("Framework for building REST APIs on ASP.NET Core with minimal code.", "Фреймворк для створення REST API на ASP.NET Core з мінімумом коду."),
        "magicalizer.svg",
        "https://magicalizer.net/",
        cancellationToken
      ),
      await this.CreateProjectAsync(
        "Platformus",
        ("Open source CMS on ASP.NET Core, designed for developers.", "Відкрита CMS на ASP.NET Core, створена для розробників."),
        "platformus.svg",
        "https://platformus.net/",
        cancellationToken
      )
    ];
  }

  private async Task<int> CreateProjectAsync(string name, (string En, string Uk) description, string logo, string url, CancellationToken cancellationToken)
  {
    return await this.CreateObjectAsync("Project", new Dictionary<string, JsonElement> {
      ["Name"] = JsonSerializer.SerializeToElement(name),
      ["Description"] = Localized(description),
      ["Logo"] = JsonSerializer.SerializeToElement(await this.CreateFileAsync(
        logo,
        ($"{name} logo", $"Логотип {name}"),
        cancellationToken
      )),
      ["Url"] = JsonSerializer.SerializeToElement(url)
    }, cancellationToken);
  }

  // The skills (shown as the tags of different widths), the positions set their order.
  private async Task CreateSkillsAsync(CancellationToken cancellationToken)
  {
    string[] names = [".NET / C#", "ASP.NET Core", "HTML / CSS / JS", "Flutter / Dart", "SQL Server", "PostgreSQL", "SQLite", "Azure", "AWS"];

    for (int i = 0; i < names.Length; i++)
    {
      await this.CreateObjectAsync("Skill", new Dictionary<string, JsonElement> {
        ["Name"] = JsonSerializer.SerializeToElement(names[i]),
        ["Position"] = JsonSerializer.SerializeToElement((i + 1) * 10)
      }, cancellationToken);
    }
  }

  private async Task CreateHomePageAsync(List<int> sectionIds, List<int> projectIds, CancellationToken cancellationToken)
  {
    await this.CreateObjectAsync("HomePage", new Dictionary<string, JsonElement> {
      ["Url"] = JsonSerializer.SerializeToElement("/"),
      ["Title"] = Localized(("Dmitry Sikorsky — Software Architect", "Дмитро Сікорський — архітектор програмного забезпечення")),
      ["MetaDescription"] = Localized((
        "Dmitry Sikorsky is a senior software engineer, technical lead, and system architect from Kyiv, the author of Platformus and Magicalizer.",
        "Дмитро Сікорський — старший інженер-програміст, технічний лідер і системний архітектор із Києва, автор Платформуса й Magicalizer."
      )),
      ["FullName"] = Localized(("Dmitry Sikorsky", "Дмитро Сікорський")),
      ["Position"] = Localized(("Senior software engineer, technical lead, system architect", "Старший інженер-програміст, технічний лідер, системний архітектор")),
      ["Introduction"] = Localized((
        "I’ve been in software development for over 25 years—it’s my career, my craft, and my lifelong hobby.",
        "Я займаюся розробкою програмного забезпечення понад 25 років — це одночасно моя робота і хобі."
      )),
      ["Photo"] = JsonSerializer.SerializeToElement(await this.CreateFileAsync(
        "photo.jpg",
        ("Dmitry Sikorsky photo", "Фотографія Дмитра Сікорського"),
        cancellationToken
      )),
      ["Sections"] = JsonSerializer.SerializeToElement(sectionIds),
      ["Projects"] = JsonSerializer.SerializeToElement(projectIds)
    }, cancellationToken);
  }

  private async Task<List<int>> CreateCategoriesAsync(CancellationToken cancellationToken)
  {
    return [
      await this.CreateCategoryAsync(("Platformus", "Платформус"), "Primary", cancellationToken),
      await this.CreateCategoryAsync(("Architecture", "Архітектура"), "Dark", cancellationToken),
      await this.CreateCategoryAsync(("Flutter", "Flutter"), "Info", cancellationToken),
      await this.CreateCategoryAsync(("Notes", "Нотатки"), "Warning", cancellationToken)
    ];
  }

  private async Task<int> CreateCategoryAsync((string En, string Uk) name, string color, CancellationToken cancellationToken)
  {
    return await this.CreateObjectAsync("Category", new Dictionary<string, JsonElement> {
      ["Name"] = Localized(name),
      ["Color"] = JsonSerializer.SerializeToElement(color)
    }, cancellationToken);
  }

  // The tags of the posts (the English and Ukrainian names differ only where the word is translated).
  private async Task<List<int>> CreateTagsAsync(CancellationToken cancellationToken)
  {
    return [
      await this.CreateTagAsync(("dotnet", "dotnet"), cancellationToken),
      await this.CreateTagAsync(("csharp", "csharp"), cancellationToken),
      await this.CreateTagAsync(("aspnetcore", "aspnetcore"), cancellationToken),
      await this.CreateTagAsync(("dart", "dart"), cancellationToken),
      await this.CreateTagAsync(("cms", "cms"), cancellationToken),
      await this.CreateTagAsync(("api", "api"), cancellationToken),
      await this.CreateTagAsync(("opensource", "opensource"), cancellationToken),
      await this.CreateTagAsync(("patterns", "патерни"), cancellationToken),
      await this.CreateTagAsync(("performance", "продуктивність"), cancellationToken),
      await this.CreateTagAsync(("tips", "поради"), cancellationToken)
    ];
  }

  private async Task<int> CreateTagAsync((string En, string Uk) name, CancellationToken cancellationToken)
  {
    return await this.CreateObjectAsync("Tag", new Dictionary<string, JsonElement> {
      ["Name"] = Localized(name)
    }, cancellationToken);
  }

  // Twelve placeholder posts (Lorem ipsum, the same in both languages), two weeks apart, the categories in turn (with
  // the cover of the category), each one with two or three tags that suit its category. They are created from the
  // oldest one, so the RSS feed (it orders the items by the creation time) has the newest first. The two latest posts
  // get the comments.
  private async Task CreatePostsAsync(List<int> categoryIds, List<int> tagIds, CancellationToken cancellationToken)
  {
    string?[] coverIds = [
      await this.CreateFileAsync("cover-platformus.svg", ("Layers of a platform", "Шари платформи"), cancellationToken),
      await this.CreateFileAsync("cover-architecture.svg", ("Connected blocks of a system", "Пов’язані блоки системи"), cancellationToken),
      await this.CreateFileAsync("cover-flutter.svg", ("Diagonal shapes", "Діагональні фігури"), cancellationToken),
      await this.CreateFileAsync("cover-notes.svg", ("A notebook and a pencil", "Блокнот і олівець"), cancellationToken)
    ];

    string[] titles = [
      "Lorem ipsum dolor sit amet",
      "Consectetur adipiscing elit",
      "Sed do eiusmod tempor",
      "Incididunt ut labore et dolore",
      "Magna aliqua ut enim",
      "Ad minim veniam quis nostrud",
      "Exercitation ullamco laboris",
      "Nisi ut aliquip ex ea commodo",
      "Duis aute irure dolor",
      "In reprehenderit in voluptate",
      "Velit esse cillum dolore",
      "Excepteur sint occaecat cupidatat"
    ];

    string[] previews = [
      "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
      "Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat.",
      "Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur.",
      "Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum."
    ];

    // The indexes of the tags of each post (see CreateTagsAsync).
    int[][] postTags = [
      [0, 4, 6],
      [7, 5],
      [3, 8],
      [9, 1],
      [2, 4],
      [0, 7, 8],
      [3, 5],
      [9, 6],
      [0, 2, 5],
      [7, 1],
      [3, 9],
      [1, 8]
    ];

    DateTime firstPublicationDate = new DateTime(2026, 6, 1);

    for (int i = 0; i < titles.Length; i++)
    {
      string title = titles[i];
      string preview = previews[i % previews.Length];
      int postId = await this.CreateObjectAsync("Post", new Dictionary<string, JsonElement> {
        ["Url"] = JsonSerializer.SerializeToElement("/blog/" + title.ToLowerInvariant().Replace(' ', '-')),
        ["Category"] = JsonSerializer.SerializeToElement(categoryIds[i % categoryIds.Count]),
        ["Tags"] = JsonSerializer.SerializeToElement(postTags[i].Select(t => tagIds[t]).ToList()),
        ["Title"] = Localized((title, title)),
        ["Cover"] = JsonSerializer.SerializeToElement(coverIds[i % coverIds.Length]),
        ["Preview"] = Localized((preview, preview)),
        ["Content"] = Localized((PostContent(preview), PostContent(preview))),
        ["PublicationDate"] = JsonSerializer.SerializeToElement(firstPublicationDate.AddDays(i * 14).ToString("yyyy-MM-dd"))
      }, cancellationToken);

      if (i == titles.Length - 2)
        await this.CreateCommentAsync(postId, "Olena", "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor!", cancellationToken);

      if (i == titles.Length - 1)
      {
        await this.CreateCommentAsync(postId, "Andrii", "Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat.", cancellationToken);
        await this.CreateCommentAsync(postId, "Mark", "Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur.", cancellationToken);
      }
    }
  }

  private async Task CreateCommentAsync(int postId, string name, string text, CancellationToken cancellationToken)
  {
    await this.CreateObjectAsync("Comment", new Dictionary<string, JsonElement> {
      ["Post"] = JsonSerializer.SerializeToElement(postId),
      ["Name"] = JsonSerializer.SerializeToElement(name),
      ["Text"] = JsonSerializer.SerializeToElement(text)
    }, cancellationToken);
  }

  private async Task CreateBlogPageAsync(CancellationToken cancellationToken)
  {
    await this.CreateObjectAsync("BlogPage", new Dictionary<string, JsonElement> {
      ["Url"] = JsonSerializer.SerializeToElement("/blog"),
      ["Title"] = Localized(("My blog", "Мій блог")),
      ["MetaDescription"] = Localized((
        "Notes of Dmitry Sikorsky on software architecture, .NET, Flutter, and Platformus.",
        "Нотатки Дмитра Сікорського про архітектуру програмного забезпечення, .NET, Flutter і Платформус."
      ))
    }, cancellationToken);
  }

  // The page the visitor sees after sending a message (its markup is in "Views/MessageSentPage.cshtml").
  private async Task CreateMessageSentPageAsync(CancellationToken cancellationToken)
  {
    await this.CreateObjectAsync("MessageSentPage", new Dictionary<string, JsonElement> {
      ["Url"] = JsonSerializer.SerializeToElement("/message-sent"),
      ["Title"] = Localized(("Thank you!", "Дякую!")),
      ["MetaDescription"] = Localized(("Your message is sent.", "Ваше повідомлення надіслано.")),
      ["Text"] = Localized(("Your message is sent, I’ll reply to you soon.", "Ваше повідомлення надіслано, я скоро вам відповім.")),
      ["ButtonText"] = Localized(("Back to the home page", "На головну"))
    }, cancellationToken);
  }

  // The file from the "Seed" folder is uploaded to the root folder of the file manager (not to the temporary one, which
  // files the object service moves to the folder of the object), the properties just refer to it. Returns the ID of the
  // file, or null if it isn't found. The alternative texts are set by editing the created file (as in the file
  // manager), the image tag helper uses the one of the current culture.
  private async Task<string?> CreateFileAsync(string name, (string En, string Uk) alt, CancellationToken cancellationToken)
  {
    string path = Path.Combine(AppContext.BaseDirectory, "Seed", name);

    if (!System.IO.File.Exists(path))
      return null;

    await using FileStream stream = System.IO.File.OpenRead(path);
    Platformus.Core.Domain.Models.File file = await this.fileService.CreateAsync(
      new Platformus.Core.Domain.Models.File { Name = name },
      stream,
      cancellationToken
    );

    file.LocalizedFiles = [
      new Platformus.Core.Domain.Models.LocalizedFile { Culture = new Platformus.Core.Domain.Models.Culture { Id = "en" }, Alt = alt.En },
      new Platformus.Core.Domain.Models.LocalizedFile { Culture = new Platformus.Core.Domain.Models.Culture { Id = "uk" }, Alt = alt.Uk }
    ];

    await this.fileService.EditAsync(file, cancellationToken);
    return file.Id;
  }

  private async Task<int> CreateObjectAsync(string classCode, Dictionary<string, JsonElement> values, CancellationToken cancellationToken)
  {
    Platformus.Content.Domain.Models.Class @class = (await this.classCache.GetAsync(new ClassFilter { Code = new StringFilter { Equals = classCode } }, cancellationToken))!;
    Dictionary<string, object?> @object = await this.objectService.CreateAsync(@class, values, ObjectService.AllCultures, isPublished: true, cancellationToken);

    return (int)@object[ObjectFields.Id]!;
  }

  // The menu links to the sections of the home page by their anchors, and to the blog page.
  private async Task CreateMenuAsync(CancellationToken cancellationToken)
  {
    Menu menu = new Menu { Name = "Main", Code = "Main", MaxDepth = 1, MenuItems = [] };

    AddMenuItem(menu, "#about", 1, ("About me", "Про мене"));
    AddMenuItem(menu, "#projects", 2, ("My projects", "Мої проєкти"));
    AddMenuItem(menu, "/blog", 3, ("My blog", "Мій блог"));
    AddMenuItem(menu, "#contacts", 4, ("My contacts", "Мої контакти"));
    this.dbContext.Add(menu);
    await this.dbContext.SaveChangesAsync(cancellationToken);
  }

  // The submissions are saved as the objects of the messages class (the field codes match the member codes). After the
  // submission the visitor sees the "message sent" page (in the language of the page the form is sent from).
  private async Task CreateFeedbackFormAsync(CancellationToken cancellationToken)
  {
    int messageClassId = await this.dbContext.Set<Class>().Where(c => c.Code == "Message").Select(c => c.Id).FirstAsync(cancellationToken);
    Form form = new Form {
      Name = "Feedback",
      Code = "Feedback",
      RedirectUrl = "/message-sent",
      LocalizedForms = [
        new LocalizedForm { CultureId = "en", SubmitButtonTitle = "Send message" },
        new LocalizedForm { CultureId = "uk", SubmitButtonTitle = "Надіслати повідомлення" }
      ],
      Fields = [
        CreateField("Name", FieldTypes.TextBox, 1, ("Your name", "Ваше ім’я")),
        CreateField("Email", FieldTypes.TextBox, 2, ("Your email", "Ваша електронна пошта")),
        CreateField("Text", FieldTypes.TextArea, 3, ("Your message", "Ваше повідомлення"))
      ]
    };

    this.dbContext.Add(form);
    this.dbContext.Add(new FormHandler {
      Form = form,
      CSharpClassName = typeof(ObjectFormHandler).FullName!,
      Parameters = JsonSerializer.Serialize(new Dictionary<string, object> { [ObjectFormHandler.ClassParameter] = messageClassId }),
      Position = 1
    });

    await this.dbContext.SaveChangesAsync(cancellationToken);
  }

  // The comments are saved by the handler of the sample (it finds the post by the URL of the page the form is sent
  // from), the visitor returns to the post (there is no redirect URL) and sees the comment at once.
  private async Task CreateCommentFormAsync(CancellationToken cancellationToken)
  {
    Form form = new Form {
      Name = "Comment",
      Code = "Comment",
      LocalizedForms = [
        new LocalizedForm { CultureId = "en", SubmitButtonTitle = "Add comment" },
        new LocalizedForm { CultureId = "uk", SubmitButtonTitle = "Додати коментар" }
      ],
      Fields = [
        CreateField("Name", FieldTypes.TextBox, 1, ("Your name", "Ваше ім’я")),
        CreateField("Text", FieldTypes.TextArea, 2, ("Your comment", "Ваш коментар"))
      ]
    };

    this.dbContext.Add(form);
    this.dbContext.Add(new FormHandler { Form = form, CSharpClassName = typeof(CommentFormHandler).FullName!, Position = 1 });
    await this.dbContext.SaveChangesAsync(cancellationToken);
  }

  // The plain HTML (as the rich text editor makes it): the paragraphs, a heading, and a list.
  private static string PostContent(string preview)
  {
    return
      $"<p>{preview} Nulla facilisi morbi tempus iaculis urna id volutpat lacus laoreet. Viverra accumsan in nisl nisi scelerisque eu ultrices vitae auctor.</p>" +
      "<p>Pellentesque habitant morbi tristique senectus et netus et malesuada fames. Amet consectetur adipiscing elit pellentesque habitant morbi tristique. Mauris pharetra et ultrices neque ornare aenean euismod elementum nisi.</p>" +
      "<h2>Tempor orci dapibus</h2>" +
      "<p>Faucibus a pellentesque sit amet porttitor eget dolor morbi non. Arcu cursus euismod quis viverra nibh cras pulvinar mattis nunc:</p>" +
      "<ul><li>Volutpat consequat mauris nunc congue nisi vitae.</li><li>Aliquam sem fringilla ut morbi tincidunt augue interdum.</li><li>Eget nunc lobortis mattis aliquam faucibus purus in massa.</li></ul>" +
      "<p>Diam maecenas ultricies mi eget mauris pharetra et ultrices neque. Ornare suspendisse sed nisi lacus sed viverra tellus in hac habitasse platea dictumst.</p>";
  }

  private static void AddMenuItem(Menu menu, string url, int position, (string En, string Uk) name)
  {
    menu.MenuItems!.Add(new MenuItem {
      Path = "/",
      Url = url,
      Position = position,
      LocalizedMenuItems = [
        new LocalizedMenuItem { CultureId = "en", Name = name.En },
        new LocalizedMenuItem { CultureId = "uk", Name = name.Uk }
      ]
    });
  }

  private static Field CreateField(string code, string fieldTypeId, int position, (string En, string Uk) name)
  {
    return new Field {
      Code = code,
      FieldTypeId = fieldTypeId,
      IsRequired = true,
      Position = position,
      LocalizedFields = [
        new LocalizedField { CultureId = "en", Name = name.En },
        new LocalizedField { CultureId = "uk", Name = name.Uk }
      ]
    };
  }

  private static Member CreateMember(string code, string name, string memberTypeId, int position, bool isLocalizable = false, bool isTitle = false, bool isShownInList = false, bool isFilterable = false, string? parameters = null)
  {
    return new Member {
      Name = name,
      Code = code,
      MemberTypeId = memberTypeId,
      IsTitle = isTitle,
      IsShownInList = isShownInList,
      IsFilterable = isFilterable,
      Parameters = parameters,
      IsLocalizable = isLocalizable,
      Position = position
    };
  }

  private static string? Parameters(bool isRequired = false, int? maxLength = null)
  {
    Dictionary<string, object> parameters = [];

    if (isRequired)
      parameters[MemberTypeParameters.IsRequired] = true;

    if (maxLength != null)
      parameters[MemberTypeParameters.MaxLength] = maxLength;

    return parameters.Count == 0 ? null : JsonSerializer.Serialize(parameters);
  }

  private static JsonElement Localized((string En, string Uk) value)
  {
    return JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["en"] = value.En, ["uk"] = value.Uk });
  }
}
