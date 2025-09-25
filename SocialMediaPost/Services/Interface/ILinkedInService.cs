using SocialMediaPost.Dtos;

namespace SocialMediaPost.Services.Interface
{
    public interface ILinkedInService
    {
        // Generate LinkedIn authorization URL for OAuth
        Uri GetAuthorizationUrl(string state, string redirectUri);


        // Exchange code for access/refresh tokens and persist them
        Task<Response<bool>> ExchangeCodeAndStoreTokenAsync(string userId, string code, string redirectUri);

        // Publish a text post to LinkedIn on behalf of the user
        Task<Response<string>> PublishTextPostAsync(string userId, string text);
    }

}
