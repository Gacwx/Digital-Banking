using DigitalBanking.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Read API settings from configuration
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] 
    ?? "https://localhost:5001";

// Add services to the container
builder.Services.AddControllersWithViews();

// Add HttpContextAccessor (required for AuthTokenHandler)
builder.Services.AddHttpContextAccessor();

// Register AuthTokenHandler
builder.Services.AddTransient<AuthTokenHandler>();

// Configure named HttpClient for DigitalBanking API with AuthTokenHandler
builder.Services.AddHttpClient("DigitalBankingApi", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddHttpMessageHandler<AuthTokenHandler>();

// Add ApiClient service
builder.Services.AddScoped<IApiClient, ApiClient>();

// Add session support for storing JWT token
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add cookie authentication so [Authorize] works in MVC controllers
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

// Enable authentication/authorization middleware
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
