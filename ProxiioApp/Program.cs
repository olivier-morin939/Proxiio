using Entities.Contexts;
using Services;
using ServiceContracts;
using Microsoft.EntityFrameworkCore;
using RepositoryContracts;
using Repository;
using Serilog;

namespace CRUDCoursesApp
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Setup Serilog
            builder.Host.UseSerilog((HostBuilderContext context, IServiceProvider services, LoggerConfiguration loggerConfiguration) =>
            {
                loggerConfiguration.ReadFrom.Configuration(context.Configuration).ReadFrom.Services(services);
            });

            builder.Services.AddControllersWithViews();

            // Adding others logic related services
            builder.Services.AddTransient<IEncryptionsService, EncryptionsService>();

            // Adding the services related to accessing the repositories
            builder.Services.AddScoped<IUsersService, UsersService>();
            builder.Services.AddScoped<IComunitiesService, ComunitiesService>();
            builder.Services.AddScoped<IPostsService, PostsService>();
            builder.Services.AddScoped<IComunityMembersService, ComunityMembersService>();
            builder.Services.AddScoped<IReportsService, ReportsService>();
            builder.Services.AddScoped<ISignalsService, SignaslService>();
            builder.Services.AddScoped<IPostLikesService, PostLikeService>();

            // Adding the services related to repositories accessing the data store
            builder.Services.AddScoped<IUsersRepository, UsersRepository>();
            builder.Services.AddScoped<IComunitiesRepository, ComunitiesRepository>();
            builder.Services.AddScoped<IPostsRepository, PostsRepository>();
            builder.Services.AddScoped<ISignalsRepository, SignalsRepository>();
            builder.Services.AddScoped<IReportsRepository, ReportsRepository>();
            builder.Services.AddScoped<IPostLikesRepository, PostLikeRepository>();

            if (builder.Environment.IsDevelopment())
            {
                // Add rotativa exe file
                Rotativa.AspNetCore.RotativaConfiguration.Setup("wwwroot", wkhtmltopdfRelativePath: "Rotativa");

                // Add the context to use EF Core
                builder.Services.AddDbContext<ApplicationDbContext>(
                    options => options.UseSqlServer(
                        builder.Configuration.GetConnectionString("DefaultConnection"),
                        sqlServerOptions => sqlServerOptions.EnableRetryOnFailure())
                );
            }
            

            var app = builder.Build();
            app.UseSerilogRequestLogging();

            if(builder.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
                

            app.UseRouting();
            app.UseStaticFiles();
            app.MapGet("/", () => Results.LocalRedirect("~/admin"));
            app.MapControllers();
            app.Run();
        }
    }
}
