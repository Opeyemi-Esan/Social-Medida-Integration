using SocialMediaPost.Models;

namespace SocialMediaPost.Services.Interface
{
    public interface IJwtService
    {
        Task<string> CreateTokenAsync(User user);
    }
}
