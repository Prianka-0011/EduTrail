using EduTrail.Infrastructure;
using EduTrail.Application;
using EduTrail.Application.QuestionCatalog;
using EduTrail.Infrastructure.Data;
using EduTrail.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using EduTrail.API.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using EduTrail.API.Hubs;
using Microsoft.AspNetCore.HttpOverrides;
using static EduTrail.Shared.CustomCategory;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();

// Per-user rate limit for the code-execution endpoints (run-code, submit).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("code-exec", httpContext =>
    {
        var key = httpContext.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                  ?? httpContext.Connection.RemoteIpAddress?.ToString()
                  ?? "anon";
        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(key,
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Typed HTTP client for the Python question sandbox service.
builder.Services.AddHttpClient<IPythonQuestionClient, PythonQuestionClient>(client =>
{
    var baseUrl = builder.Configuration["PythonService:BaseUrl"] ?? "http://localhost:8001";
    client.BaseAddress = new Uri(baseUrl);
});

// Typed HTTP client for the isolated code-runner service (C/C++ execution).
builder.Services.AddHttpClient<ICodeRunnerClient, CodeRunnerClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CodeRunner:BaseUrl"] ?? "http://localhost:8002");
    client.DefaultRequestHeaders.Add("X-Runner-Secret", builder.Configuration["CodeRunner:Secret"] ?? "");
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebSpa", policy =>
    {
        policy.WithOrigins(
                "https://mangrovenode.com",
                "https://www.mangrovenode.com",
                "http://localhost:4200",
                "https://localhost:4200"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)
        )
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var token = context.Request.Cookies[AuthsVariable.AuthTokenName];
            if (!string.IsNullOrWhiteSpace(token))
                context.Token = token;

            return Task.CompletedTask;
        }
    };
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;

    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.Migrate();

    // Import the legacy questions/<slug>/ folders into the database (idempotent).
    var registry = scope.ServiceProvider
        .GetRequiredService<EduTrail.Application.QuestionCatalog.Generation.IQuestionGeneratorRegistry>();
    var seeder = new QuestionSeeder(context, registry);
    var questionsPath = QuestionSeeder.ResolvePath(builder.Configuration["QuestionCatalog:QuestionsPath"]);
    if (questionsPath is not null)
    {
        var summary = await seeder.SeedAsync(questionsPath);
        Console.WriteLine($"[QuestionSeeder] created {summary.Created}, already present {summary.AlreadyPresent}, " +
                          $"skipped (no generator): {string.Join(", ", summary.SkippedNoGenerator)}");
    }
    else
    {
        Console.WriteLine("[QuestionSeeder] questions directory not found; skipping import.");
    }
}

app.UseForwardedHeaders();
app.UseRouting();
app.UseSwagger();
app.UseSwaggerUI();
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    // app.UseSwagger();
    // app.UseSwaggerUI();

    app.MapGet("/", context =>
    {
        context.Response.Redirect("/swagger");
        return Task.CompletedTask;
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.UseHsts();
}

app.UseCors("AllowWebSpa");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.UseGlobalExceptionHandler();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<PostDiscussionHub>("/hubs/post-discussion");

app.Run();