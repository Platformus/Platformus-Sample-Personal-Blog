# Platformus Sample Personal Blog

A personal website with a blog built with [Platformus](https://platformus.net/), a simple headless CMS for .NET
developers: the home page of the [Personal Website](https://github.com/Platformus/Platformus-Sample-Personal-Website)
sample with the latest posts, the blog page with the categories, the tags, and the paging, and the posts with the
comments, in English and Ukrainian. The posts are placeholders (Lorem ipsum).

**[Live demo](https://personal-blog-demo.platformus.net/)** · [Admin panel](https://personal-blog-demo.platformus.net/admin) (log in as `admin@platformus.net` with the password
`Platformus123!`). Feel free to change anything there, the content is reset regularly.

![The blog page of the site](images/blog.png)

![The page of a post](images/post.png)

## What It Shows

- the pages with their own URLs and templates (the posts), related to the categories and the tags;
- a list filtered by the category and the tag, with the paging and the cached pages;
- a form handler of your own: the comments are published under the posts;
- the RSS feed;
- the home page widgets of the admin panel (the new comments and messages).

![A post in the admin panel](images/admin-post.png)

## Quick Start

With the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) installed, clone the repository and run the
`PersonalBlog` project:

```
git clone https://github.com/Platformus/Platformus-Sample-Personal-Blog.git
cd Platformus-Sample-Personal-Blog
dotnet run --project PersonalBlog
```

Or open `PersonalBlog.slnx` in Visual Studio or Rider and run the same project. No database server is needed, and
Platformus is restored from NuGet.

On the first start the app creates the SQLite database (`personal-blog.db`), the administrator, and the content (see
`ContentSeeder.cs`), then:

| What | Where |
|---|---|
| The site | http://localhost:5202 (it redirects to `/en` or `/uk` by the language of the browser) |
| The blog | http://localhost:5202/en/blog |
| The RSS feed | http://localhost:5202/blog/rss.xml |
| The admin panel | http://localhost:5202/admin, log in as `admin@platformus.net` with the password `Platformus123!` |

The email and the password are the same in all the samples and are published here, so change them (and
`AccessTokenGenerator:ServerKey` in `appsettings.json`) before you publish a site made from the sample.

To start again with the original content, stop the app and delete `personal-blog.db` and the `files` folder in the
`PersonalBlog` folder.

## Structure

| Folder | Contents |
|---|---|
| `PersonalBlog` | The website: the setup (`Program.cs`), the content created on the first start (`ContentSeeder.cs`, `Seed`), the view components, the views, and their models |
| `PersonalBlog.Admin` | The admin panel (Blazor WebAssembly), hosted by the website: the ready one with the widgets of the comments and the messages |

The content can be replaced in the admin panel, or in `ContentSeeder.cs` and the `Seed` folder before the first start.
The design is made with [Bootstrap](https://getbootstrap.com/) and its icons, with only a few styles of its own.

## How It Works

The home page, the projects, the skills, the feedback form, and the "message sent" page are the same as in the
[Personal Website](https://github.com/Platformus/Platformus-Sample-Personal-Website#how-it-works) sample. The blog adds:

- The posts (the `Post` class) are the pages: each one has a URL (e.g. `/blog/lorem-ipsum-dolor-sit-amet`) and is
  rendered with the template named by its class (`Views/Post.cshtml`), its model is `PostViewModel`. A post refers to
  its category (the `Category` class) and its tags (the `Tag` class, a multiple relation), they are mapped to
  `CategoryViewModel` and `TagViewModel` with the post.
- A category has a color (a Bootstrap theme color, e.g. `Primary` or `Warning`), its badge
  (`Views/Shared/_Category.cshtml`) is above the titles of the posts.
- The tags are shown with "#" (e.g. `#dotnet`) on the cards and under the content of the posts
  (`Views/Shared/_Tags.cshtml`), each one is the link to the blog page filtered by it (`/en/blog?tag=12`).
- The `blog` section of the home page shows the three latest posts (the `LatestPosts` view component) as the cards with
  the covers, the same as the blog page (`Views/Shared/_PostCard.cshtml`). The lists load `PostPreviewViewModel`, it
  has no content, so the content isn't loaded.
- The blog page is the only object of the `BlogPage` class with the URL `/blog`. The `Posts` view component shows a
  page of the posts, the newest first, filtered by the category and the tag: all of them are in the query string
  (`/en/blog?category=5&tag=12&page=2`), the cached pages vary by it. The selected tag is shown next to the categories,
  its cross resets it.
- The comments (the `Comment` class) refer to their posts, the `Comments` view component loads the ones of the post.
  The comment form passes only its fields (the name and the text), so its handler
  (`FormHandlers/CommentFormHandler.cs`, registered in `Program.cs`) finds the post by the URL of the page the form is
  sent from and creates a published comment. The visitor returns to the post (the form has no redirect URL) and sees it.
- The texts of the templates (e.g. "All posts") are set with the `T` helper (`ViewHelpers.cs`), as they are the part of
  the design. The menu link to the blog is active on the blog page and the posts.

## Learn More

- [The article about this sample](https://docs.platformus.net/guide/samples/personal-blog.html)
- [Lists](https://docs.platformus.net/guide/website/lists.html)
- [Comments of the visitors](https://docs.platformus.net/guide/recipes/comments.html)
- [Installation](https://docs.platformus.net/guide/getting-started/installation.html): start your own project from the
  template

The other samples:

| Sample | What it shows |
|---|---|
| [Personal Website](https://github.com/Platformus/Platformus-Sample-Personal-Website) | The simplest one: everything is content, and the code is only the views |
| [Headless Blog](https://github.com/Platformus/Platformus-Sample-Headless-Blog) | The same blog with the site on Next.js, updated by the webhooks |
| [Ecommerce](https://github.com/Platformus/Platformus-Sample-Ecommerce) | An online store: its own module with the products, the cart, and the orders |
| [Fitness App Backend](https://github.com/Platformus/Platformus-Sample-Fitness-App-Backend) | The API and the admin panel of a mobile app, without a site |

## Links

Platformus: https://platformus.net/

Documentation: https://docs.platformus.net/

Sources on GitHub: https://github.com/Platformus/Platformus

Author: https://sikorsky.pro/

## License

Licensed under the [Apache License 2.0](LICENSE.txt), see also [NOTICE.txt](NOTICE.txt).
