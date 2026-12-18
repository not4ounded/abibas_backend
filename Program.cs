using abibas_back.JWT;
using abibas_back.JWT.Interfaces;
using abibas_back.Models;
using abibas_back.Services.Classes;
using abibas_back.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using System.Threading.RateLimiting;

namespace abibas_back
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var connectionString = builder.Configuration.GetConnectionString("AppDbContext") ?? throw new InvalidOperationException("Connection string 'AppDbContext' not found.");
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

            // Add services to the container.

            builder.Services.AddControllers().AddJsonOptions(options =>
            {
                // converts enum to str
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            });
            builder.Services.AddAuthorization();
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

            builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(IJWTOptions.SectionName)); // конфигурируем authoptions из secrets.json

            builder.Services.AddOptions<AuthOptions>()
                .Bind(builder.Configuration.GetSection(IJWTOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddScoped<ITokenService, TokenService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IOrderService, OrderService>();
            builder.Services.AddSingleton<IJWTProvider, JwtProvider>();
            builder.Services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearerOptions>();

            // CORS c параметрами 
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("FrontendPolicy", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials();
                });
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Вставлять сюда access-токен (без 'Bearer') для авторизации"
                });

                options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecuritySchemeReference("Bearer", doc),
                        new List<string>()
                    }
                });

                options.EnableAnnotations();
            });

            // лимит на запросы по айпи
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy("IpRateLimit", HttpContext => RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 50, 
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0 
                    }));
            });

            var app = builder.Build();


            app.UseCors("FrontendPolicy");

            // Middleware для обработки непредвиденных ошибок
            app.UseExceptionHandler(errApp =>
            {
                errApp.Run(async context =>
                {
                    var feature = context.Features.Get<IExceptionHandlerFeature>();
                    var ex = feature?.Error;

                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    context.Response.ContentType = "application/json";

                    await context.Response.WriteAsJsonAsync(new
                    {
                        error = "Внутренняя ошибка сервера"
                    });
                });
            });
            app.UseAuthentication();
            app.UseAuthorization();

            // Создание роли админа с данными в secrets.json
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                var email = cfg["Admin:Email"]?.Trim().ToLower();
                var pass = cfg["Admin:Password"]?.Trim();
                var firstName = cfg["Admin:FirstName"]?.Trim();
                var lastName = cfg["Admin:LastName"]?.Trim();
                var phoneNum = cfg["Admin:PhoneNum"]?.Trim();

                if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(pass) && !string.IsNullOrEmpty(firstName)
                    && !string.IsNullOrEmpty(lastName) && !string.IsNullOrEmpty(phoneNum))
                {
                    var admin = await db.UserItems.FirstOrDefaultAsync(i => i.Email == email);
                    if (admin == null)
                    {
                        db.UserItems.Add(new UserItem
                        {
                            FirstName = firstName,
                            LastName = lastName,
                            PhoneNum = phoneNum,
                            Email = email,
                            PasswordHash = BCrypt.Net.BCrypt.HashPassword(pass),
                            AgreeToTerms = true,
                            Role = Enums.RoleStatus.AdminRole
                        });

                        await db.SaveChangesAsync();
                    }
                    else if (admin.Role != Enums.RoleStatus.AdminRole)
                    {
                        admin.Role = Enums.RoleStatus.AdminRole;
                        await db.SaveChangesAsync();
                    }
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "abibas_back_v1");
                    //options.RoutePrefix = string.Empty; swagger на корне сайта 
                });
            }

            app.UseHttpsRedirection();

            app.UseRateLimiter();
            app.MapControllers();

            await app.RunAsync();
        }
    }
}
