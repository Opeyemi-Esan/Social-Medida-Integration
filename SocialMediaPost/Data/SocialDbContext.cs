using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SocialMediaPost.Models;

namespace SocialMediaPost.Data
{
    public class SocialDbContext : IdentityDbContext<User>
    {
            public SocialDbContext(DbContextOptions<SocialDbContext> options) : base(options)
            {
            }
            public DbSet<LinkedInToken> LinkedInTokens { get; set; }
    }
}
