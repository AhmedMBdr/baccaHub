using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Web.BLL.ServicesInterfaces;


using Web.DAL.Context;
using Web.DAL.Entites;
using Web.BLL.ServicesImplement;
using Web.BLL;
using Web.Infrastructure;
namespace Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddDbContext<EcommerceDbContext>(options => options.UseSqlServer(connectionString, b => b.MigrationsAssembly("Web")));
            builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                //options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;



            }).AddEntityFrameworkStores<EcommerceDbContext>()

            .AddDefaultTokenProviders();


            builder.Services.AddScoped<IAuthService, AuthService>();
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
            builder.Services.AddScoped<IPayoutService, PayoutService>();
            builder.Services.AddScoped<ICommunityService, CommunityService>();
            builder.Services.AddScoped<ICertificateService, CertificateService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<ISupportTicketService, SupportTicketService>();
            builder.Services.AddControllersWithViews(options => SecurityConfiguration.ConfigureMvcSecurity(options));
            builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
            builder.Services.AddHsts(SecurityConfiguration.ConfigureHsts);
            builder.Services.AddRateLimiter(SecurityConfiguration.ConfigureRateLimiter);

            var app = builder.Build();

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

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }
            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Courses}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
