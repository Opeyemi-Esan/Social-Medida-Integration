using SocialMediaPost.Dtos;
using SocialMediaPost.Models;
using SocialMediaPost.Services.Interface;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace SocialMediaPost.Services.Implementation
{
    public class FacebookService : IFacebookService
    {
        private readonly HttpClient _httpClient;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly ILogger<FacebookService> _logger;  

        public FacebookService(HttpClient httpClient, IConfiguration config, ILogger<FacebookService> logger)
        {
            _httpClient = httpClient;
            _clientId = config["Facebook:ClientId"];
            _clientSecret = config["Facebook:ClientSecret"];
            _logger = logger;
        }

        public Response<Uri> GetAuthorizationUrl(string state)
        {
            try
            {
                var redirectUri = "https://localhost:7113/facebook/callback";
                var url = $"https://www.facebook.com/v18.0/dialog/oauth?client_id={_clientId}&redirect_uri={redirectUri}&scope=email,public_profile,pages_show_list,pages_manage_posts,pages_read_engagement&state={state}";

                return new Response<Uri>
                {
                    IsSuccess = true,
                    Data = new Uri(url),
                    Message = "Authorization URL generated successfully."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating authorization URL.");
                return new Response<Uri>
                {
                    IsSuccess = false,
                    Data = null,
                    Message = $"Error generating authorization URL: {ex.Message}"
                };
            }
        }


        public async Task<Response<string>> ExchangeCodeForTokenAsync(string code, string redirectUri)
        {
            try
            {
                var url = $"https://graph.facebook.com/v18.0/oauth/access_token?client_id={_clientId}&redirect_uri={redirectUri}&client_secret={_clientSecret}&code={code}";

                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    return new Response<string> 
                    { 
                        IsSuccess = false, 
                        Message = "Failed to exchange code for token." 
                    };
                }

                var content = await response.Content.ReadAsStringAsync();
                var json = JsonDocument.Parse(content);

                var token = json.RootElement.GetProperty("access_token").GetString();
                return new Response<string> 
                { 
                    IsSuccess = true, 
                    Data = token, 
                    Message = "Token exchanged successfully." 
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exchanging code for token.");
                return new Response<string> 
                { 
                    IsSuccess = false, 
                    Message = $"Exception occurred: {ex.Message}" 
                };
            }
        }

        public async Task<Response<FacebookPostResult>> PublishTextPostAsync(string accessToken, string pageId, string message)
        {
            try
            {
                var url = $"https://graph.facebook.com/{pageId}/feed";

                var payload = new Dictionary<string, string>
                {
                    { "message", message },
                    { "access_token", accessToken }
                };

                var content = new FormUrlEncodedContent(payload);
                var response = await _httpClient.PostAsync(url, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Failed to publish post. Response: {Response}", responseBody);
                    return new Response<FacebookPostResult>
                    {
                        IsSuccess = false,
                        Message = "Failed to publish post."
                    };
                }

                using var json = JsonDocument.Parse(responseBody);
                var postId = json.RootElement.GetProperty("id").GetString(); // e.g. "123456789_987654321"

                var result = new FacebookPostResult
                {
                    PageId = pageId,
                    PostId = postId,
                    Permalink = $"https://www.facebook.com/{postId.Replace("_", "/posts/")}"
                };

                return new Response<FacebookPostResult>
                {
                    IsSuccess = true,
                    Data = result,
                    Message = "Post published successfully."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing post to Facebook.");
                return new Response<FacebookPostResult>
                {
                    IsSuccess = false,
                    Message = $"Exception occurred: {ex.Message}"
                };
            }
        }


        public async Task<Response<List<FacebookPage>>> GetPagesAsync(string userAccessToken)
    {
        var url = $"https://graph.facebook.com/v19.0/me/accounts?access_token={userAccessToken}";
        using var client = new HttpClient();
        var response = await client.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            return new Response<List<FacebookPage>>
            {
                IsSuccess = false,
                Message = "Failed to fetch Facebook Pages.",
                Data = null,
                StatusCode = response.StatusCode
            };
        }

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);

        var pages = new List<FacebookPage>();
        foreach (var item in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            pages.Add(new FacebookPage
            {
                Id = item.GetProperty("id").GetString(),
                Name = item.GetProperty("name").GetString(),
                AccessToken = item.GetProperty("access_token").GetString()
            });
        }

        if (pages.Count == 0)
        {
            return new Response<List<FacebookPage>>
            {
                IsSuccess = false,
                Message = "No pages found for this user.",
                Data = new List<FacebookPage>(),
                StatusCode = HttpStatusCode.NotFound
            };
        }

        return new Response<List<FacebookPage>>
        {
            IsSuccess = true,
            Message = "Pages retrieved successfully.",
            Data = pages,
            StatusCode = HttpStatusCode.OK
        };
    }

        public async Task<Response<List<FacebookPostResult>>> GetPagePostsAsync(string pageId, string pageAccessToken)
        {
            try
            {
                var url = $"https://graph.facebook.com/{pageId}/posts?fields=id,message,created_time,permalink_url&access_token={pageAccessToken}";
                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Failed to fetch posts: {Error}", error);
                    return new Response<List<FacebookPostResult>>
                    {
                        IsSuccess = false,
                        Message = "Failed to fetch posts.",
                        Data = null,
                        StatusCode = response.StatusCode
                    };
                }

                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);

                var posts = new List<FacebookPostResult>();
                foreach (var post in doc.RootElement.GetProperty("data").EnumerateArray())
                {
                    posts.Add(new FacebookPostResult
                    {
                        PostId = post.GetProperty("id").GetString(),
                        Message = post.TryGetProperty("message", out var msg) ? msg.GetString() : "(No message)",
                        Permalink = post.TryGetProperty("permalink_url", out var link) ? link.GetString() : null
                    });
                }

                return new Response<List<FacebookPostResult>>
                {
                    IsSuccess = true,
                    Message = "Posts retrieved successfully.",
                    Data = posts,
                    StatusCode = HttpStatusCode.OK
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching page posts.");
                return new Response<List<FacebookPostResult>>
                {
                    IsSuccess = false,
                    Message = $"Exception occurred: {ex.Message}",
                    Data = null,
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }
    }

}
