using PersonalBlog.Admin;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Platformus.Content.Admin;
using Platformus.Core.Admin;
using Platformus.Core.Admin.Extensions;
using Platformus.Installation.Admin;

// The admin panel of the site: the standard sections of Platformus (the content, the files, the access, and the
// configuration) and the Blog dropdown (see PersonalBlogAdminModule.cs), without the pages of its own. The rich text
// editor (TinyMCE) is loaded from the CDN, so the site works without copying its files.
WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddPlatformusAdmin(p => p
  .AddModule<InstallationAdminModule>()
  .AddModule<ContentAdminModule>()
  .AddModule<PersonalBlogAdminModule>()
);

// The URLs of the website start with the cultures (as in its Program.cs), so the links to its pages do too.
builder.Services.Configure<WebsiteOptions>(o => o.UseCultureSegment = true);
builder.Services.Configure<TinyMCEOptions>(o => o.ScriptSrc = "https://cdn.jsdelivr.net/npm/tinymce@8.10.2/tinymce.min.js");
await builder.Build().RunAsync();
