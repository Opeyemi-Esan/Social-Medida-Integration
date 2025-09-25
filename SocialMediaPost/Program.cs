using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using SocialMediaPost.Data;
using SocialMediaPost.Models;
using SocialMediaPost.Repository.Implementation;
using SocialMediaPost.Repository.Interface;
using SocialMediaPost.Services.Implementation;
using SocialMediaPost.Services.Interface;
using System;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var logDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");

// Ensure directory exists
if (!Directory.Exists(logDirectory))
{
    Directory.CreateDirectory(logDirectory);
}

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(logDirectory, "log.txt"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 10,             
        shared: true                            
    )
    .CreateLogger();

builder.Host.UseSerilog();
Log.Information("Application starting up...");

// DB + Identity
builder.Services.AddDbContext<SocialDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<User, IdentityRole>(opts =>
{
    opts.Password.RequireNonAlphanumeric = false;
    opts.Password.RequireUppercase = false;
})
    .AddEntityFrameworkStores<SocialDbContext>()
    .AddDefaultTokenProviders();




// JWT
//var jwtCfg = builder.Configuration.GetSection("Jwt");
//var key = Encoding.UTF8.GetBytes(jwtCfg["Key"]);

//builder.Services.AddAuthentication(options =>
//{
//    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//})
//.AddJwtBearer(options =>
//{
//    options.RequireHttpsMetadata = true;
//    options.SaveToken = true;
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuer = true,
//        ValidIssuer = jwtCfg["Issuer"],
//        ValidateAudience = true,
//        ValidAudience = jwtCfg["Audience"],
//        ValidateIssuerSigningKey = true,
//        IssuerSigningKey = new SymmetricSecurityKey(key),
//        ValidateLifetime = true
//    };
//});


builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

// HttpClientFactory for LinkedIn (named client)
builder.Services.AddHttpClient("linkedin", client =>
{
    client.BaseAddress = new Uri("https://api.linkedin.com/");
});

// DI - app services & repos
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<ILinkedInService, LinkedInService>();
builder.Services.AddScoped<IFacebookService, FacebookService>();
builder.Services.AddSession();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSession();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
