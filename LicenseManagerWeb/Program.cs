using LicenseManagerWeb.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

//// === Database ===
builder.Services.AddDbContext<LicenseManagerContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("License")));

// HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// === Authentication ===
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "MyCookieAuth";          // Cookie là default
    options.DefaultChallengeScheme = "MyCookieAuth"; // Challenge mặc định là cookie
})
.AddCookie("MyCookieAuth", options =>
{
    options.Cookie.Name = "MyCookieAuth";
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = false;
})
.AddGoogle(googleOptions =>
{
    googleOptions.ClientId = builder.Configuration["Authentication:Google:ClientId"];
    googleOptions.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

    // Khi login Google, luôn prompt chọn tài khoản
    googleOptions.Events.OnRedirectToAuthorizationEndpoint = context =>
    {
        var redirectUri = context.RedirectUri;
        if (!redirectUri.Contains("prompt=select_account"))
        {
            redirectUri += (redirectUri.Contains("?") ? "&" : "?") + "prompt=select_account";
        }
        context.Response.Redirect(redirectUri);
        return Task.CompletedTask;
    };
})
.AddFacebook(facebookOptions =>
{
    facebookOptions.AppId = builder.Configuration["Authentication:Facebook:AppId"];
    facebookOptions.AppSecret = builder.Configuration["Authentication:Facebook:AppSecret"];

    // (Không bắt buộc) nếu bạn muốn luôn bắt re-auth cho mọi lần:
    // facebookOptions.AuthorizationEndpoint += "?auth_type=reauthenticate";

    // Xử lý sự kiện: khi user hủy hoặc có lỗi, ta sẽ redirect tới trang login Facebook lại
    facebookOptions.Events = new Microsoft.AspNetCore.Authentication.OAuth.OAuthEvents
    {
        OnRemoteFailure = context =>
        {
            // Nếu là access_denied (user nhấn Hủy)
            var isAccessDenied = context.Failure != null &&
                                 context.Failure.Message?.IndexOf("access_denied", StringComparison.OrdinalIgnoreCase) >= 0;

            // Lấy endpoint authorizaton hiện tại (ví dụ: https://www.facebook.com/v10.0/dialog/oauth)
            var authorizationEndpoint = facebookOptions.AuthorizationEndpoint;

            // Tạo redirect_uri (phải khớp với valid redirect URI bạn khai báo trong Facebook App)
            var request = context.Request;
            var redirectUri = $"{request.Scheme}://{request.Host}{facebookOptions.CallbackPath}";

            // Các scope bạn muốn yêu cầu
            var scope = "email,public_profile";

            if (isAccessDenied)
            {
                // Tránh vòng lặp vô hạn: đếm số lần user hủy liên tiếp bằng cookie (fb_cancel_count)
                int cancelCount = 0;
                if (context.Request.Cookies.TryGetValue("fb_cancel_count", out var val) && int.TryParse(val, out var parsed))
                {
                    cancelCount = parsed;
                }

                // Nếu đã hủy >= 2 lần, fallback về trang login app (tránh lặp vô hạn)
                if (cancelCount >= 2)
                {
                    // Xoá cookie đếm (dọn dẹp)
                    context.Response.Cookies.Delete("fb_cancel_count");
                    context.Response.Redirect("/Account/Login");
                    context.HandleResponse();
                    return Task.CompletedTask;
                }

                // Tăng counter và lưu cookie (HttpOnly, Secure)
                context.Response.Cookies.Append("fb_cancel_count", (cancelCount + 1).ToString(), new CookieOptions
                {
                    HttpOnly = true,
                    Secure = request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    MaxAge = TimeSpan.FromMinutes(5)
                });

                // Xây dựng URL tới Facebook OAuth endpoint để yêu cầu login lại (buộc hiện form login)
                // Chú ý: auth_type=reauthenticate sẽ yêu cầu re-login (nhập mật khẩu) nếu Facebook hỗ trợ
                var fbLoginUrl =
                    $"{authorizationEndpoint}?client_id={Uri.EscapeDataString(facebookOptions.AppId)}" +
                    $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                    $"&response_type=code" +
                    $"&scope={Uri.EscapeDataString(scope)}" +
                    $"&auth_type=reauthenticate";

                // Redirect đến Facebook login page
                context.Response.Redirect(fbLoginUrl);
                context.HandleResponse();
                return Task.CompletedTask;
            }
            else
            {
                // Lỗi khác -> quay về trang login app với thông báo lỗi
                context.Response.Redirect("/Account/Login?error=login_failed");
                context.HandleResponse();
                return Task.CompletedTask;
            }
        },

        // Khi login thành công, dọn cookie đếm fb_cancel_count để reset lại
        OnTicketReceived = context =>
        {
            try
            {
                context.Response.Cookies.Delete("fb_cancel_count");
            }
            catch { /* ignore */ }

            return Task.CompletedTask;
        }
    };
});

// === Global Authorization ===
var requireAuthPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AuthorizeFilter(requireAuthPolicy));
});



// Cho phép upload file (avatar)
builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = 50 * 1024 * 1024; // 50MB
});
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50 * 1024 * 1024; // 50MB
});


// Email service
builder.Services.AddScoped<LicenseManagerWeb.Services.IEmailService, LicenseManagerWeb.Services.EmailService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// IMPORTANT: If you rely on session/cookies inside auth events, ensure UseSession is before authentication.
// In your original code UseSession was after UseAuthentication; it's safer to call UseSession BEFORE UseAuthentication
app.UseSession();

// Authentication + Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
