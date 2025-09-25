using SocialMediaPost.Dtos;
using SocialMediaPost.Models;
using SocialMediaPost.Repository.Interface;
using SocialMediaPost.Services.Interface;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SocialMediaPost.Services.Implementation
{
    public class LinkedInService : ILinkedInService
    {
        private readonly ILogger<LinkedInService> _logger;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _factory;
        private readonly IUserRepository _userRepository;
        public LinkedInService(ILogger<LinkedInService> logger, IUserRepository userRepository, IConfiguration configuration, IHttpClientFactory factory)
        {
            _logger = logger;
            _userRepository = userRepository;
            _configuration = configuration;
            _factory = factory;
        }
        public async Task<Response<bool>> ExchangeCodeAndStoreTokenAsync(string userId, string code, string redirectUri)
        {
            try
            {
                var clientId = _configuration["LinkedIn:ClientId"];
                var clientSecret = _configuration["LinkedIn:ClientSecret"];

                var client = _factory.CreateClient();
                var form = new Dictionary<string, string>
                {
                    {"grant_type","authorization_code"},
                    {"code", code},
                    {"redirect_uri", redirectUri},
                    {"client_id", clientId},
                    {"client_secret", clientSecret}
                };

                using var res = await client.PostAsync("https://www.linkedin.com/oauth/v2/accessToken", new FormUrlEncodedContent(form));
                if (!res.IsSuccessStatusCode)
                {
                    return new Response<bool>
                    {
                        IsSuccess = false,
                        Message = $"Failed to exchange token: {res.StatusCode}",
                        StatusCode = res.StatusCode
                    };
                }

                var json = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var accessToken = root.GetProperty("access_token").GetString();
                var expiresIn = root.GetProperty("expires_in").GetInt32();
                var refreshToken = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;

                // Get member URN
                var apiClient = _factory.CreateClient("linkedin");
                apiClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                apiClient.DefaultRequestHeaders.Add("X-Restli-Protocol-Version", "2.0.0");

                var meResp = await apiClient.GetAsync("v2/me");
                if (!meResp.IsSuccessStatusCode)
                {
                    return new Response<bool>
                    {
                        IsSuccess = false,
                        Message = $"Failed to fetch LinkedIn profile: {meResp.StatusCode}",
                        StatusCode = meResp.StatusCode
                    };
                }

                var meJson = await meResp.Content.ReadAsStringAsync();
                using var meDoc = JsonDocument.Parse(meJson);

                var id = meDoc.RootElement.GetProperty("id").GetString();
                var urn = $"urn:li:person:{id}";

                var token = new LinkedInToken
                {
                    UserId = userId,
                    AccessToken = accessToken,
                    ExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn),
                    LinkedInMemberUrn = urn,
                    RefreshToken = refreshToken
                };

                await _userRepository.SaveLinkedInTokenAsync(token);

                return new Response<bool>
                {
                    Data = true,
                    IsSuccess = true,
                    Message = "LinkedIn token saved successfully",
                    StatusCode = HttpStatusCode.OK
                };
            }
            catch (Exception ex)
            {
                return new Response<bool>
                {
                    Data = false,
                    IsSuccess = false,
                    Message = $"Error: {ex.Message}",
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }


        public Uri GetAuthorizationUrl(string state, string redirectUri)
        {
            var clientId = _configuration["LinkedIn:ClientId"];
            if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(redirectUri))
                throw new InvalidOperationException("Missing LinkedIn configuration or redirectUri.");

            var encodedRedirect = Uri.EscapeDataString(redirectUri);
            var scopes = Uri.EscapeDataString(_configuration["LinkedIn:Scopes"] ?? "");
            var url = $"https://www.linkedin.com/oauth/v2/authorization" +
                      $"?response_type=code" +
                      $"&client_id={clientId}" +
                      $"&redirect_uri={encodedRedirect}" +
                      $"&state={state}" +
                      $"&scope={scopes}";

            _logger.LogInformation("LinkedIn ClientId: {id}", _configuration["LinkedIn:ClientId"]);
            _logger.LogInformation("Computed redirectUri: {r}", redirectUri);
            _logger.LogInformation("Registered Scopes: {s}", _configuration["LinkedIn:Scopes"]);

            return new Uri(url);
        }


        public async Task<Response<string>> PublishTextPostAsync(string userId, string text)
        {
            try
            {
                var token = await _userRepository.GetLinkedInTokenAsync(userId);
                if (token == null || token.Data == null || token.Data.ExpiresAt <= DateTime.UtcNow)
                {
                    return new Response<string>
                    {
                        Message = "LinkedIn token missing or expired",
                        IsSuccess = false,
                        StatusCode = HttpStatusCode.Unauthorized
                    };
                }

                var client = _factory.CreateClient("linkedin");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Data.AccessToken);
                client.DefaultRequestHeaders.Add("X-Restli-Protocol-Version", "2.0.0");

                // Construct request payload
                var body = new
                {
                    author = token.Data.LinkedInMemberUrn,
                    lifecycleState = "PUBLISHED",
                    specificContent = new Dictionary<string, object>
                    {
                        ["com.linkedin.ugc.ShareContent"] = new
                        {
                            shareCommentary = new { text },
                            shareMediaCategory = "NONE"
                        }
                    },
                    visibility = new Dictionary<string, string>
                    {
                        ["com.linkedin.ugc.MemberNetworkVisibility"] = "PUBLIC"
                    }
                };

                var json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var resp = await client.PostAsync("v2/ugcPosts", content);

                if (resp.IsSuccessStatusCode)
                {
                    return new Response<string>
                    {
                        Data = await resp.Content.ReadAsStringAsync(), // LinkedIn returns post URN here
                        Message = "Post published successfully",
                        IsSuccess = true,
                        StatusCode = HttpStatusCode.OK
                    };
                }

                return new Response<string>
                {
                    Message = $"Failed to publish post: {resp.ReasonPhrase}",
                    IsSuccess = false,
                    StatusCode = resp.StatusCode
                };
            }
            catch (Exception ex)
            {
                return new Response<string>
                {
                    Message = $"Exception occurred: {ex.Message}",
                    IsSuccess = false,
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }


    }
}
