using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SocialMediaPost.Models
{
    public class LinkedInToken
    {

        [Key]
        public string Id { get; set; } 
        public string AccessToken { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string LinkedInMemberUrn { get; set; } 
        public string RefreshToken { get; set; }

        [ForeignKey("Id")]
        public string UserId { get; set; }
        public User User { get; set; }
    }
}
