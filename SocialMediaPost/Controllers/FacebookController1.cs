using Microsoft.AspNetCore.Mvc;
using SocialMediaPost.Models;
using SocialMediaPost.Services.Interface;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

public class FacebookController : Controller
{
    private readonly IFacebookService _facebookService;
    private readonly ILogger<FacebookController> _logger;
    private readonly HttpClient _httpClient;

    public FacebookController(IFacebookService facebookService, HttpClient httpClient, ILogger<FacebookController> logger)
    {
        _facebookService = facebookService;
        _httpClient = httpClient;
        _logger = logger;
    }

    // Step 1: Show "Login with Facebook" button
    [HttpGet]
    public IActionResult LoginWithFacebook()
    {
        var response = _facebookService.GetAuthorizationUrl(Guid.NewGuid().ToString());

        if (!response.IsSuccess)
        {
            ViewBag.Error = response.Message;
            return View("Error");
        }

        ViewBag.AuthUrl = response.Data.ToString();
        return View(); // Views/Facebook/Login.cshtml
    }

    [HttpGet("facebook/callback")]
    public async Task<IActionResult> Callback(string code, string state)
    {
        if (string.IsNullOrEmpty(code))
        {
            return View("Error", new ErrorViewModel
            {
                Message = "Authorization code was not provided.",
                RequestId = HttpContext.TraceIdentifier
            });
        }

        var response = await _facebookService.ExchangeCodeForTokenAsync(code, "https://localhost:7113/facebook/callback");

        if (!string.IsNullOrEmpty(Request.Query["error"]))
        {
            return View("Error", new ErrorViewModel
            {
                Message = Request.Query["error_description"],
                RequestId = HttpContext.TraceIdentifier
            });
        }

        if (!response.IsSuccess)
        {
            return View("Error", new ErrorViewModel
            {
                Message = response.Message,
                RequestId = HttpContext.TraceIdentifier
            });
        }

        HttpContext.Session.SetString("AccessToken", response.Data);

        ViewBag.Success = true;
        return View("Callback");
    }



    // Step 3: Show a form to enter a message
    [HttpGet]
    public IActionResult PostMessage()
    {
        return View(); 
    }

    // Step 4: Publish a message to the Page
    [HttpPost]
    public async Task<IActionResult> PostMessage(string message)
    {
        try
        {
            var userToken = HttpContext.Session.GetString("AccessToken")?.ToString();

            if (string.IsNullOrEmpty(userToken))
            {
                return View("Error", new ErrorViewModel
                {
                    Message = "User access token not found. Please login again.",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            // 1. Get the page access token from Graph API
            var accountsUrl = $"https://graph.facebook.com/me/accounts?access_token={userToken}";
            var accountsResponse = await _httpClient.GetAsync(accountsUrl);
            var accountsJson = await accountsResponse.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(accountsJson);
            var page = doc.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();

            if (page.ValueKind == JsonValueKind.Undefined)
            {
                return View("Error", new ErrorViewModel
                {
                    Message = "No managed pages found for this user.",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var pageId = page.GetProperty("id").GetString();
            var pageAccessToken = page.GetProperty("access_token").GetString();

            // 2. Publish the post using the Page Access Token
            var response = await _facebookService.PublishTextPostAsync(pageAccessToken, pageId, message);

            if (!response.IsSuccess)
            {
                return View("Error", new ErrorViewModel
                {
                    Message = response.Message,
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            return View(response.Data);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error publishing post to Facebook.");
            return View("Error", new ErrorViewModel
            {
                Message = "An error occurred while publishing the post.",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ViewPosts()
    {
        var userToken = HttpContext.Session.GetString("AccessToken")?.ToString();
        if (string.IsNullOrEmpty(userToken))
        {
            return RedirectToAction("Login");
        }

        // 1. Get Page Access Token
        var accountsUrl = $"https://graph.facebook.com/me/accounts?access_token={userToken}";
        var accountsResponse = await _httpClient.GetAsync(accountsUrl);
        var accountsJson = await accountsResponse.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(accountsJson);
        var page = doc.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();

        if (page.ValueKind == JsonValueKind.Undefined)
        {
            return View("Error", new ErrorViewModel { Message = "No managed pages found." });
        }

        var pageId = page.GetProperty("id").GetString();
        var pageAccessToken = page.GetProperty("access_token").GetString();

        // 2. Get posts
        var posts = await _facebookService.GetPagePostsAsync(pageId, pageAccessToken);

        return View(posts);
    }
}
