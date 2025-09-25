using SocialMediaPost.Dtos;
using SocialMediaPost.Models;

namespace SocialMediaPost.Repository.Interface
{
    public interface IUserRepository
    {
        Task<Response<User>> GetUserByIdAsync(string userId);
        Task<Response<string>> RegisterUser(RegisterDto registerDto);
        Task<Response<User>> Login(LoginDto loginDto);
        Task<Response<string>> SaveLinkedInTokenAsync(LinkedInToken token);
        Task<Response<LinkedInToken>> GetLinkedInTokenAsync(string userId);
        Task<Response<string>> DeleteUserAsync(string Id);
    }
}
