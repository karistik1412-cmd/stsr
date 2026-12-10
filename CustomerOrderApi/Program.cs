using CustomerOrderApi.Data;
using CustomerOrderApi.Filters;
using CustomerOrderApi.Hubs;
using CustomerOrderApi.Middleware;
using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// === 1. Чёткая строка подключения к SQL Server (localhost\SQLEXPRESS, БД ProductDb) ===
var connectionString = SqlConnectionConfig.GetConnectionString(builder.Configuration);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// === 2. Настройка контроллеров + Глобальный фильтр проверки моделей (Лабораторная № 9) ===
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelAttribute>();
});

// Чтобы глобальный фильтр ValidateModelAttribute срабатывал явно (а не перехватывался до вызова фильтра):
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

// === 3. Защита от CSRF: встроенный механизм Anti-Forgery токенов + JWT ===
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "XSRF-COOKIE";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// === 4. Ограничение частоты запросов — Rate Limiting (Лабораторная № 9) ===
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromSeconds(10);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
});

// === 5. Настройка ASP.NET Identity ===
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// === 6. Настройка JWT-аутентификации (без вывода секретных токенов в логи — Лабораторная № 9) ===
var jwtSettings = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // Поддержка передачи токена для SignalR /chatHub через query access_token
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        },
        OnAuthenticationFailed = context =>
        {
            // Конфиденциальные данные (сам JWT-токен) исключены из логов!
            Console.WriteLine($"[AUTH WARNING] Ошибка проверки JWT на маршруте {context.Request.Path}: {context.Exception.GetType().Name}");
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            var email = context.Principal?.FindFirstValue(ClaimTypes.Email);
            var roles = context.Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value);
            Console.WriteLine($"[AUTH OK] Пользователь: {email}, Роли: {string.Join(", ", roles ?? Enumerable.Empty<string>())}");
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();
builder.Services.AddScoped<ITokenService, TokenService>();

// === 7. Кэш, внешний HttpClient, фоновый сервис и SignalR ===
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("CurrencyClient", client =>
{
    client.BaseAddress = new Uri("https://api.exchangerate-api.com/v4/latest/");
});
builder.Services.AddScoped<CurrencyService>();
builder.Services.AddHostedService<CurrencyBackgroundService>();
builder.Services.AddSignalR();

// === 8. Генерация и настройка Swagger с поддержкой JWT Bearer и CSRF заголовка ===
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Customer Order API — Лабораторные № 9 и № 10",
        Version = "v1",
        Description = "API для управления клиентами, заказами и товарами (БД ProductDb + Docker Compose). " +
                      "Реализована защита от SQL-инъекций, XSS, CSRF, валидация Data Annotations, глобальные фильтры, " +
                      "глобальная обработка ошибок (ProblemDetails), Rate Limiting (429), безопасное логирование и Docker-контейнеризация.",
        Contact = new OpenApiContact
        {
            Name = "ПолесГУ — Современные технологии серверной разработки",
            Email = "admin@example.com"
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    // Авторизация по JWT в Swagger UI (достаточно вставить сам токен или "Bearer {токен}")
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите JWT-токен, полученный в POST /api/Auth/login (без слова Bearer — Swagger подставит его сам)."
    });

    // Поддержка заголовка X-CSRF-TOKEN в Swagger UI для тестирования защиты от CSRF
    options.AddSecurityDefinition("CsrfToken", new OpenApiSecurityScheme
    {
        Name = "X-CSRF-TOKEN",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Необязательно для обычных JWT-методов. Для POST /api/Secure/csrf-protected-action вставьте csrfToken из GET /api/Secure/csrf-token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "CsrfToken"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// === 9. Автоматическая подготовка таблиц в SQL Server (ProductDb) и создание администратора ===
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("Подключение к базе данных SQL Server: {DbDescription}",
        SqlConnectionConfig.DescribeSafe(connectionString));

    try
    {
        var dbContext = services.GetRequiredService<AppDbContext>();
        await DatabaseSchemaInitializer.EnsureLab9SchemaAsync(dbContext, connectionString, logger);

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        var roles = new[] { "Admin", "User" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        const string adminEmail = "admin@example.com";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
                logger.LogInformation("Создан администратор по умолчанию: {AdminEmail}", adminEmail);
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Ошибка при инициализации базы данных SQL Server. Проверьте, запущен ли SQL Server (SQLEXPRESS) и выполнена ли настройка БД.");
    }
}

// === 10. Глобальная обработка ошибок через Middleware с ProblemDetails (Лабораторная № 9) ===
// Стектрейсы и внутренняя информация скрыты от клиента
app.UseExceptionHandler("/error");
app.MapMethods("/error", new[] { "GET", "POST", "PUT", "DELETE" }, (HttpContext context) =>
{
    var feature = context.Features.Get<IExceptionHandlerFeature>();
    return Results.Problem(
        title: "An error occurred while processing your request.",
        detail: feature?.Error.Message,
        statusCode: StatusCodes.Status500InternalServerError);
}).AllowAnonymous();

// === 11. Swagger UI (включён для удобного запуска и проверки всех методов) ===
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Customer Order API v1 (Lab 9)");
    options.DocumentTitle = "CustomerOrderApi — Swagger UI (Лабораторная № 9)";
});

app.UseStaticFiles();

// Собственные Middleware логирования (без секретов) и тайминга
app.UseMiddleware<LoggingMiddleware>();
app.UseMiddleware<TimingMiddleware>();

app.UseRouting();

// Подключение Rate Limiter (возвращает 429 Too Many Requests при превышении лимита)
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/chatHub");

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/status", () => Results.Ok(new
{
    status = "API is running",
    lab = "Лабораторные работы № 9 и № 10 — Безопасность API + Docker Compose",
    database = SqlConnectionConfig.DescribeSafe(connectionString),
    runningInContainer = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true"
})).AllowAnonymous();

app.Run();
