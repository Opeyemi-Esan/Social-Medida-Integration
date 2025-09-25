using Microsoft.AspNetCore.Identity;

namespace SocialMediaPost.Models
{
    public class User : IdentityUser
    {
        public string FullName { get; set; }
        public LinkedInToken LinkedInToken { get; set; }
        public bool IsDeleted { get; set; }
    }
}
