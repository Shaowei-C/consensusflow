using CoreUtil;

var builder = WebApplication.CreateBuilder(args);

// CoreUtil: Basis 靜態類別需要 IHttpContextAccessor
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddMemoryCache();

builder.Services.AddControllersWithViews();

var apiBaseUrl = builder.Configuration["ApiClient:BaseUrl"] ?? "http://localhost:5123";
builder.Services.AddHttpClient("ApiClient", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

var app = builder.Build();

// CoreUtil: 初始化 Basis，讓 [Auth2] attribute 可正確解析 SSO cookie
Basis.Configure(app.Services.GetRequiredService<IHttpContextAccessor>(), app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
