using Microsoft.EntityFrameworkCore;
using PersonalBlog;
using PersonalBlog.FormHandlers;
using Platformus.Content.Api;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Core.Admin.Hosting.Extensions;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Data.Extensions;
using Platformus.Files.Extensions;
using Platformus.Installation.Api;
using Platformus.Installation.Api.Extensions;
using Platformus.Website;
using Platformus.Website.Extensions;
using Platformus.Website.Rss;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connectionString = builder.Configuration.GetConnectionString("Default")!;

builder.Services.AddDbContext<DbContext, PersonalBlogDbContext>(options => options.UseSqlite(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

builder.Services.AddPlatformusFiles();

// The pages are the objects with the URLs, each one is rendered with the view of its class (e.g. the posts with
// "Views/Post.cshtml"), their URLs start with the cultures ("/en/blog", "/uk/blog"). The posts are in the RSS feed too.
builder.Services.Configure<WebsiteOptions>(options => {
  options.UseCultureSegment = true;
  options.RssFeeds.Add(new RssFeed { Path = "/blog/rss.xml", Title = "Dmitry Sikorsky’s blog", ClassCode = "Post", DescriptionMemberCode = "Preview" });
});

// The comment form is handled by the sample's handler (it needs the URL of the page the form is sent from).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IFormHandler, CommentFormHandler>();
builder.Services.AddScoped<ContentSeeder>();

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();

// The installer creates the administrator from the configuration, and the seeder creates the content (see below). Both
// skip what exists already, so they break nothing on the next starts, but in production it's better to remove them
// after the first start, so the app doesn't do this extra work on every start.
await app.InstallPlatformusAsync();

// The classes, the pages, the posts, the menu, and the forms are created on the first start.
using (IServiceScope scope = app.Services.CreateScope())
  await scope.ServiceProvider.GetRequiredService<ContentSeeder>().SeedAsync();

if (!app.Environment.IsDevelopment())
  app.UseHsts();

app.UseHttpsRedirection();
app.UsePlatformusAdmin();
app.UseStaticFiles();

// A page has the only URL: e.g. "/en/about/" and "/EN/about" are redirected to "/en/about".
app.UsePlatformusWebsite();
// The cultures of the site are the ones created in the admin panel (English, the default one, and Ukrainian), the
// visitor gets the site in the language of the URL or the browser (when the root is opened) or in the default one.
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();
app.MapPlatformusWebsite();
app.Run();
