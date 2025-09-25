using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Crypto.Generators;
using SocialMediaPost.Data;
using SocialMediaPost.Dtos;
using SocialMediaPost.Models;
using SocialMediaPost.Repository.Interface;
using SocialMediaPost.Services.Interface;
using System.Net;

namespace SocialMediaPost.Repository.Implementation
{
    public class UserRepository : IUserRepository
    {
        private readonly SocialDbContext _context;
        private readonly ILogger<UserRepository> _logger;
        private readonly IJwtService _jwtService;
        public UserRepository(SocialDbContext context, ILogger<UserRepository> logger, IJwtService jwtService)
        {
            _context = context;
            _logger = logger;
            _jwtService = jwtService;
        }
        public async Task<Response<string>> RegisterUser(RegisterDto registerDto)
        {
            try
            {
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == registerDto.Email);
                if (existingUser != null)
                {
                    return new Response<string> 
                    { 
                        Message = "User already exists", 
                        IsSuccess = false,
                        StatusCode = HttpStatusCode.BadRequest
                    };
                }

                var user = new User
                {
                    Id = Guid.NewGuid().ToString(),
                    FullName = registerDto.FullName,
                    Email = registerDto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                    IsDeleted = false
                };
                await _context.Users.AddAsync(user);
                await _context.SaveChangesAsync();
                return new Response<string> 
                { 
                    Data = user.Id, 
                    Message = "User registered successfully", 
                    IsSuccess = true,
                    StatusCode = HttpStatusCode.OK
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering user");
                return new Response<string>
                {
                    Message = "User already exists",
                    IsSuccess = false,
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }

        public async Task<Response<string>> DeleteUserAsync(string Id)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == Id && !u.IsDeleted);
                if (user == null)
                {
                    return new Response<string>
                    {
                        Message = "User not found",
                        IsSuccess = false,
                        StatusCode = HttpStatusCode.NotFound
                    };
                }
                user.IsDeleted = true;
                await _context.SaveChangesAsync();
                return new Response<string>
                {
                    Message = "User deleted successfully",
                    IsSuccess = true,
                    StatusCode = HttpStatusCode.OK
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                return new Response<string>
                {
                    Message = "Error deleting user",
                    IsSuccess = false,
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }

        public async Task<Response<LinkedInToken>> GetLinkedInTokenAsync(string userId)
        {
            try
            {
                var token = await _context.LinkedInTokens.FirstOrDefaultAsync(t => t.Id == userId);
                if (token == null)
                {
                    return new Response<LinkedInToken>
                    {
                        Message = "LinkedIn token not found",
                        IsSuccess = false,
                        StatusCode = HttpStatusCode.NotFound
                    };
                }
                return new Response<LinkedInToken>
                {
                    Data = token,
                    Message = "LinkedIn token retrieved successfully",
                    IsSuccess = true,
                    StatusCode = HttpStatusCode.OK
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving LinkedIn token");
                return new Response<LinkedInToken>
                {
                    Message = "Error retrieving LinkedIn token",
                    IsSuccess = false,
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }

        public async Task<Response<User>> GetUserByIdAsync(string Id)
        {
            try
            {
                var user = await _context.Users.Include(u => u.LinkedInToken).FirstOrDefaultAsync(u => u.Id == Id && !u.IsDeleted);
                if (user == null)
                {
                    return new Response<User>
                    {
                        Message = "User not found",
                        IsSuccess = false,
                        StatusCode = HttpStatusCode.NotFound
                    };
                }
                return new Response<User>
                {
                    Data = user,
                    Message = "User retrieved successfully",
                    IsSuccess = true,
                    StatusCode = HttpStatusCode.OK
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user");
                return new Response<User>
                {
                    Message = "Error retrieving user",
                    IsSuccess = false,
                    StatusCode = HttpStatusCode.InternalServerError
                };
            }

        }

        public async Task<Response<User>> Login(LoginDto loginDto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == loginDto.Email && !u.IsDeleted);
            if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
            {
                return new Response<User>
                {
                    Message = "Invalid email or password",
                    IsSuccess = false,
                    StatusCode = HttpStatusCode.Unauthorized
                };
            }

            return new Response<User>
            {
                Data = user,
                Message = "Login successful",
                IsSuccess = true,
                StatusCode = HttpStatusCode.OK
            };
        }


        public async Task<Response<string>> SaveLinkedInTokenAsync(LinkedInToken token)
        {
            try
            {
                var existingToken =await _context.LinkedInTokens.FirstOrDefaultAsync(t => t.Id == token.Id);
                if (existingToken != null)
                {
                    existingToken.AccessToken = token.AccessToken;
                    existingToken.ExpiresAt = token.ExpiresAt;
                    existingToken.LinkedInMemberUrn = token.LinkedInMemberUrn;
                    _context.LinkedInTokens.Update(existingToken);
                }
                else
                {
                    await _context.LinkedInTokens.AddAsync(token);
                }

                await _context.SaveChangesAsync();
                return new Response<string>
                {
                    Message = "LinkedIn token saved successfully",
                    IsSuccess = true,
                    StatusCode = HttpStatusCode.OK
                };

            }
            catch (Exception ex)
            {
               _logger.LogError(ex, "Error saving LinkedIn token");
                return new Response<string>
                {
                     Message = "Error saving LinkedIn token",
                     IsSuccess = false,
                     StatusCode = HttpStatusCode.InternalServerError
                };
            }
        }

      
    }
}
