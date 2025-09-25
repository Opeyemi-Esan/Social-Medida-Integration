using SocialMediaPost.Dtos;
using SocialMediaPost.Models;

namespace SocialMediaPost.Services.Interface
{
    public interface IFacebookService
    {
        Task<Response<FacebookPostResult>> PublishTextPostAsync(string accessToken, string pageId, string message);
        Response<Uri> GetAuthorizationUrl(string state);
        Task<Response<string>> ExchangeCodeForTokenAsync(string code, string redirectUri);
        Task<Response<List<FacebookPage>>> GetPagesAsync(string userAccessToken);
        Task<Response<List<FacebookPostResult>>> GetPagePostsAsync(string pageId, string pageAccessToken);
    }
}
