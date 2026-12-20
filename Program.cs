using MoveGame.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Render provides the port to listen on through the PORT variable.
string port = builder.Configuration["PORT"];
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls("http://0.0.0.0:" + port);
}

builder.Services.AddControllersWithViews();
builder.Services.AddDataProtection();
builder.Services.AddHttpClient();

builder.Services.AddSingleton(AppSettings.Load(builder.Configuration));
builder.Services.AddSingleton<GameRules>();
builder.Services.AddSingleton<MoveSetValidator>();
builder.Services.AddSingleton<MoveNameGenerator>();
builder.Services.AddSingleton<HmacService>();
builder.Services.AddSingleton<SecretGuard>();
builder.Services.AddSingleton<GameService>();
builder.Services.AddSingleton<HelpBotService>();

WebApplication app = builder.Build();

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
