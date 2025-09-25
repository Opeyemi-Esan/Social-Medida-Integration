using Microsoft.AspNetCore.Mvc;
using SocialMediaPost.Services.Interface;
using System.Threading.Tasks;

namespace SocialMediaPost.Controllers
{
    public class PostsController : Controller
    {
        private readonly ILinkedInService _linkedInService;

        public PostsController(ILinkedInService linkedInService)
        {
            _linkedInService = linkedInService;
        }

        // Show button to generate LinkedIn authorization URL
        [HttpGet]
        public IActionResult AuthUrl()
        {
            return View();
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GenerateAuthUrl()
        {
            var state = Guid.NewGuid().ToString("N");

            // compute redirectUri exactly as LinkedIn should be configured
            var redirectUri = Url.Action(nameof(ExchangeCode), "Posts", null, Request.Scheme);

            var url = _linkedInService.GetAuthorizationUrl(state, redirectUri);
            ViewBag.AuthorizationUrl = url.ToString();

            // store state so you can verify it later (TempData, session, DB)
            TempData["LinkedInAuthState"] = state;

            return View("AuthUrl");
        }



        // LinkedIn redirects here after user grants access
        [HttpGet]
        public async Task<IActionResult> ExchangeCode(string userId, string code, string state)
        {
            // validate state:
            var expectedState = TempData["LinkedInAuthState"] as string;
            if (string.IsNullOrEmpty(expectedState) || expectedState != state)
            {
                ViewBag.Error = "Invalid state";
                return RedirectToAction("AuthUrl");
            }

            // compute same redirectUri as before
            var redirectUri = Url.Action(nameof(ExchangeCode), "Posts", null, Request.Scheme);

            var response = await _linkedInService.ExchangeCodeAndStoreTokenAsync(userId, code, redirectUri);
            if (response.IsSuccess) TempData["SuccessMessage"] = "LinkedIn connected";
            else ViewBag.Error = response.Message;

            return RedirectToAction("Publish");
        }


        // Show publish post form
        [HttpGet]
        public IActionResult Publish()
        {
            return View();
        }

        // Handle publish post
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(string userId, string text)
        {
            var response = await _linkedInService.PublishTextPostAsync(userId, text);

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Post published to LinkedIn!";
                return RedirectToAction("Publish");
            }

            ViewBag.ErrorMessage = response.Message;
            return View();
        }
    }
}
