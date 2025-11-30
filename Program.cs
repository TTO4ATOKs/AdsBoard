using Microsoft.EntityFrameworkCore;
using Server.Data;

namespace Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            // Add CORS
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowWpfClient", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            var app = builder.Build();

            // Configure URLs first, before building pipeline
            app.Urls.Clear();
            app.Urls.Add("http://localhost:7777");
            app.Urls.Add("https://localhost:8888");

            // CORS must be early in the pipeline, before UseRouting
            app.UseCors("AllowWpfClient");

            // Configure the HTTP request pipeline.
            app.UseRouting();

            app.UseAuthorization();

            // Map controllers after routing and authorization
            app.MapControllers();

            // Configure OpenAPI after controllers
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }
            
            // Log configured routes
            Console.WriteLine("========================================");
            Console.WriteLine("Server starting on:");
            foreach (var url in app.Urls)
            {
                Console.WriteLine($"  - {url}");
            }
            Console.WriteLine("API endpoints:");
            Console.WriteLine("  GET  /api/Test - Test endpoint");
            Console.WriteLine("  POST /api/Auth/login - Login");
            Console.WriteLine("  POST /api/Auth/register - Register");
            Console.WriteLine("========================================");

            // Ensure database is created and seeded
            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    Console.WriteLine("Checking database connection...");
                    
                    // Ensure database exists (creates if doesn't exist, does nothing if exists)
                    try
                    {
                        dbContext.Database.EnsureCreated();
                        Console.WriteLine("Database verified/created successfully.");
                    }
                    catch (Exception dbEx)
                    {
                        Console.WriteLine($"Warning: Could not verify database: {dbEx.Message}");
                    }
                    
                    // Seed database only if it's empty (no users)
                    try
                    {
                        if (!dbContext.Users.Any())
                        {
                            Console.WriteLine("Database is empty. Seeding initial data...");
                            DatabaseSeeder.Seed(dbContext);
                            Console.WriteLine("Database seeded successfully.");
                        }
                        else
                        {
                            var userCount = dbContext.Users.Count();
                            var adCount = dbContext.Ads.Count();
                            var categoryCount = dbContext.Categories.Count();
                            Console.WriteLine($"Database already contains: {userCount} user(s), {adCount} ad(s), {categoryCount} categor(ies). Skipping seed.");
                        }
                    }
                    catch (Exception seedEx)
                    {
                        Console.WriteLine($"Warning: Could not seed database: {seedEx.Message}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"ERROR: Database initialization failed: {ex.Message}");
                    Console.WriteLine($"Stack trace: {ex.StackTrace}");
                    // Don't stop the server, just log the error
                }
            }

            app.Run();
        }
    }
}
