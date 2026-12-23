using Microsoft.EntityFrameworkCore;
using Platformus.Content.Data;
using Platformus.Core.Data;

namespace PersonalBlog;

public class PersonalBlogDbContext : DbContext
{
  public PersonalBlogDbContext(DbContextOptions<PersonalBlogDbContext> options) : base(options)
  {
  }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    PlatformusCoreDbContext.OnModelCreating(this, modelBuilder);
    PlatformusContentDbContext.OnModelCreating(this, modelBuilder);
    base.OnModelCreating(modelBuilder);
  }
}
