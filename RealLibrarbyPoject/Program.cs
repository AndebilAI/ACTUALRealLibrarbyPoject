using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<LibraryContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<LibraryContext>()
.AddDefaultTokenProviders();

builder.Services.AddScoped<ILibraryStore, EfLibraryStore>();
builder.Services.AddScoped<BookService>();

builder.Services.AddScoped<IMemberStore, EfMemberStore>();
builder.Services.AddScoped<MemberService>();

builder.Services.AddScoped<IPasswordResetStore, EfPasswordResetStore>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddSingleton<OutboxEmailSender>();
builder.Services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<OutboxEmailSender>());

builder.Services.AddScoped<IMemberDeletionStore, EfMemberDeletionStore>();
builder.Services.AddScoped<MemberDeletionService>();

builder.Services.AddScoped<IMemberSearchStore, EfMemberSearchStore>();
builder.Services.AddScoped<MemberSearchService>();

builder.Services.AddScoped<IMemberEditStore, EfMemberEditStore>();
builder.Services.AddScoped<MemberEditService>();

builder.Services.AddScoped<IAccountStore, EfAccountStore>();
builder.Services.AddScoped<MyAccountService>();

builder.Services.AddScoped<IRoleAdminStore, EfRoleAdminStore>();
builder.Services.AddScoped<RoleAdminService>();

// How long a reset link stays valid (default 1 hour). Tests in CI set a short value to prove expiry.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromSeconds(
        builder.Configuration.GetValue("PasswordReset:TokenLifespanSeconds", 3600)));

// Check the sign-in cookie against the database on every request (default: every 30 minutes),
// so a changed role applies on the person's next request.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// For an API: return 401/403 instead of redirecting to a login page
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("RunMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<LibraryContext>().Database.Migrate();
}

await LibrarianSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);
await RoleSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

//comment
app.Run();
