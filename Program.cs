using CampRegistration.Data;
using CampRegistration.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var dataPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataPath, "keys")));
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(_ => "請填寫此欄位。");
});
builder.Services.AddDbContext<CampDbContext>(o =>
{
    if (builder.Configuration["Database:Provider"] == "SqlServer")
        o.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    else
        o.UseSqlite($"Data Source={Path.Combine(dataPath, "camp.db")};Foreign Keys=True");
});
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Denied";
    o.Cookie.Name = "CampRegistration.Auth";
    o.ExpireTimeSpan = TimeSpan.FromHours(2);
    o.SlidingExpiration = true;
    o.Events.OnValidatePrincipal = AccountSession.ValidateAsync;
});
builder.Services.AddAuthorization();
var app = builder.Build();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Camps}/{action=Index}/{id?}");
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CampDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (app.Configuration.GetValue<bool>("Demo:SeedData"))
        await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>());
    if (app.Configuration.GetValue<bool>("Demo:AddSampleCamps"))
        await AdditionalDemoCamps.AddAsync(db);
    await RegistrationHistorySchema.EnsureAsync(db);
    var sqlOptions = new DbContextOptionsBuilder<CampDbContext>().UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=CampRegistration;Trusted_Connection=True;").Options;
    using var sqlDb = new CampDbContext(sqlOptions);
    await File.WriteAllTextAsync(Path.Combine(dataPath, "schema-sqlserver.sql"), sqlDb.Database.GenerateCreateScript());
}
app.Run();
