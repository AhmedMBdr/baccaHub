using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Web.BLL.ServicesInterfaces;
using Web.BLL.Options;


using Web.DAL.Context;
using Web.DAL.Entities;
using Web.BLL.ServicesImplement;
using Web.BLL;
using Web.Infrastructure;
namespace Web
{
    /// <summary>
    /// Composition root. Everything the app needs is registered here, in order:
    /// database + Identity -> business services -> MVC/security -> startup seeding -> HTTP pipeline.
    /// Read this file top to bottom to understand how the app is assembled.
    /// </summary>
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            // One context per HTTP request (AddDbContext is scoped by default).
            // A missing/invalid connection string fails here, at startup - good.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

            // ASP.NET Core Identity: stores users/roles in the same AppDbContext, hashes
            // passwords, manages lockout and writes the auth cookie. AddIdentity configures
            // the cookie with default paths: /Account/Login and /Account/AccessDenied,
            // which is why AccountController owns those actions.
            builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                // Identity's other defaults stay ON: require uppercase, lowercase, digit
                // and a non-alphanumeric character (the line below is commented out).
                //options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;

                // 5 wrong passwords lock the user for 5 minutes.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;



            }).AddEntityFrameworkStores<AppDbContext>()

            .AddDefaultTokenProviders();


            // Business services. One registration per Web.BLL interface. Scoped = one instance
            // per request, sharing that request's AppDbContext. This list is the map of features.
            builder.Services.AddScoped<IAuthService, AuthService>();
            // Singleton: stateless file storage, only depends on IWebHostEnvironment.
            builder.Services.AddSingleton<IInstructorDocumentStorage, InstructorDocumentStorage>();
            builder.Services.AddScoped<IUserAdminService, UserAdminService>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<ICourseService, CourseService>();
            builder.Services.AddScoped<IIdentitySeedService, IdentitySeedService>();
            builder.Services.AddScoped<ILessonService, LessonService>();
            builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
            builder.Services.AddScoped<ILessonProgressService, LessonProgressService>();
            builder.Services.AddScoped<IReviewService, ReviewService>();
            builder.Services.AddScoped<IQuizAdminService, QuizAdminService>();
            builder.Services.AddScoped<ICourseAnnouncementService, CourseAnnouncementService>();
            builder.Services.AddScoped<IQuizService, QuizService>();
            builder.Services.AddScoped<IPaymentService, PaymentService>();
            builder.Services.AddScoped<ICouponService, CouponService>();
            builder.Services.AddScoped<IPlatformSettingService, PlatformSettingService>();
            builder.Services.AddScoped<IInstructorProfileService, InstructorProfileService>();
            builder.Services.AddScoped<IStudentProfileService, StudentProfileService>();
            builder.Services.AddScoped<IPayoutService, PayoutService>();
            builder.Services.AddScoped<ICommunityService, CommunityService>();
            builder.Services.AddScoped<ICertificateService, CertificateService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<ISupportTicketService, SupportTicketService>();

            // Payment:AllowSimulatedPayments. Default is false, so card/wallet simulation
            // endpoints return 404 unless the setting is explicitly turned on.
            builder.Services.Configure<PaymentOptions>(builder.Configuration.GetSection("Payment"));

            // MVC + the global antiforgery filter (every POST must carry a token).
            builder.Services.AddControllersWithViews(options => SecurityConfiguration.ConfigureMvcSecurity(options));
            // Header name used by JS/AJAX to send the antiforgery token.
            builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
            builder.Services.AddHsts(SecurityConfiguration.ConfigureHsts);
            builder.Services.AddRateLimiter(SecurityConfiguration.ConfigureRateLimiter);

            var app = builder.Build();

            // Startup seeding (roles + optional admin/instructor accounts). It runs before
            // the app starts listening. Wrapped in try/catch so a database problem does not
            // prevent boot: the error is logged and the app runs without seeded accounts.
            try
            {
                using var scope = app.Services.CreateScope();
                var identitySeedService = scope.ServiceProvider.GetRequiredService<IIdentitySeedService>();
                await identitySeedService.SeedAsync(
                    builder.Configuration["AdminSeed:Email"],
                    builder.Configuration["AdminSeed:Password"],
                    builder.Configuration["AdminSeed:FullName"],
                    builder.Configuration["InstructorSeed:Email"],
                    builder.Configuration["InstructorSeed:Password"],
                    builder.Configuration["InstructorSeed:FullName"]);
            }
            catch (Exception exception)
            {
                app.Logger.LogError(exception, "Identity seeding failed.");
            }

            // Configure the HTTP request pipeline. Order matters:
            // errors -> HTTPS -> status pages -> routing -> rate limit -> authn -> authz -> endpoints.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }
            app.UseHttpsRedirection();
            // Turns 404/403/500 into the friendly Home/Error page.
            app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");
            app.UseRouting();
            // Must come after UseRouting (so [EnableRateLimiting] metadata is known) and
            // before UseAuthentication (reject cheap abuse before doing auth work).
            app.UseRateLimiter();

            // UseAuthentication reads the cookie and fills HttpContext.User.
            // UseAuthorization enforces [Authorize] using that user. Reversing these breaks auth.
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            // Area route first: /Admin/... and /Instructor/... must match before the default route.
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Courses}/{action=Index}/{id?}")
                .WithStaticAssets();
            // Default route: /Courses/Details/5, /Account/Login, Home/Index.
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
