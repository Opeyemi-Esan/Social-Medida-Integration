using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SocialMediaPost.Dtos;
using SocialMediaPost.Models;
using SocialMediaPost.Repository.Interface;
using System.Security.Claims;

namespace SocialMediaPost.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUserRepository _userRepository;

        public AccountController(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        // Show Register Page
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // Handle Register POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
                return View(registerDto);

            var response = await _userRepository.RegisterUser(registerDto);

            if (response.IsSuccess)
            {
                HttpContext.Session.SetString("SuccessMessage", response.Message);
                return RedirectToAction("Login");
            }

            ViewBag.ErrorMessage = response.Message;
            return View(registerDto);
        }

        // Show Login Page
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // Handle Login POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto model)
        {
                if (!ModelState.IsValid)
                    return View(model);

                var response = await _userRepository.Login(model);

                if (response.IsSuccess)
                {
                    var user = response.Data;

                    var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.UserName ?? user.Email)
                };

                var claimsIdentity = new ClaimsIdentity(
                    claims, IdentityConstants.ApplicationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
                };

                await HttpContext.SignInAsync(
                    IdentityConstants.ApplicationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                return RedirectToAction("Profile", "Account", new { id = user.Id });
            }

            // 👇 Show error if login failed
            ViewBag.ErrorMessage = "Invalid email or password";
            return View(model);
        }



        // Get User by Id
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); // retrieve from claims

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var response = await _userRepository.GetUserByIdAsync(userId);

            if (response.IsSuccess)
                return View(response.Data);

            ViewBag.ErrorMessage = response.Message;
            return RedirectToAction("Login");
        }


        // Delete User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var response = await _userRepository.DeleteUserAsync(id);

            if (response.IsSuccess)
            {
                HttpContext.Session.SetString("SuccessMessage", response.Message);
                return RedirectToAction("Register");
            }

            ViewBag.ErrorMessage = response.Message;
            return RedirectToAction("Index", "Home");
        }

        // Save LinkedIn Token
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveLinkedInToken(LinkedInToken token)
        {
            var response = await _userRepository.SaveLinkedInTokenAsync(token);

            if (response.IsSuccess)
            {
                HttpContext.Session.SetString("SuccessMessage", "LinkedIn token saved!");
                return RedirectToAction("Profile", new { id = token.UserId });
            }

            ViewBag.ErrorMessage = response.Message;
            return RedirectToAction("Profile", new { id = token.UserId });
        }

        // Get LinkedIn Token
        [HttpGet]
        public async Task<IActionResult> LinkedInToken(string userId)
        {
            var response = await _userRepository.GetLinkedInTokenAsync(userId);
            if (response.IsSuccess)
                return View(response.Data);

            ViewBag.ErrorMessage = response.Message;
            return RedirectToAction("Profile", new { id = userId });
        }
    }
}
