using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EduTrail.Infrastructure.Data;
using EduTrail.Infrastructure.Repositories;
using EduTrail.Application.Tests;
using EduTrail.Application.Courses;
using EduTrail.Application.Terms;
using EduTrail.Application.Questions;
using EduTrail.Application.Assessments;
using EduTrail.Application.QuestionTypes;
using EduTrail.Application.CourseOfferings;
using EduTrail.Application.Users;
using EduTrail.Application.Enrolements;
using EduTrail.Application.UserDashboards;
using EduTrail.Application.LabRequests;
using EduTrail.Application.Auths;
using EduTrail.Application.Shared;
using Quartz;
using EduTrail.Application.Chats;
using EduTrail.Application.HelpRequestDashboards;
using EduTrail.Application.Folders;
using EduTrail.Application.Posts;
using EduTrail.Application.QuestionCatalog;
using EduTrail.Infrastructure.Services;

namespace EduTrail.Infrastructure
{
    public static class DependencyInjection
    {
        private static string dbHost =>
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Production"
                ? "database-edu-trail"
                : "localhost";

        private static int dbPort => int.TryParse(Environment.GetEnvironmentVariable("DB_PORT"), out var port) ? port : 5432;
        private static string dbName => Environment.GetEnvironmentVariable("DB_NAME") ?? "EduTrailDb";
        private static string dbUser => Environment.GetEnvironmentVariable("DB_USER") ?? "postgres";
        private static string dbPass => Environment.GetEnvironmentVariable("DB_PASS") ?? "EduTrail123!";

        public static string GetConnectionString(string databaseName)
        {
            // return $"Server={dbHost},{dbPort};Database={databaseName};User Id={dbUser};Password={dbPass};TrustServerCertificate=True;Encrypt=False;";
            return $"Host={dbHost};Port={dbPort};Database={databaseName};Username={dbUser};Password={dbPass}";

        }

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            Console.WriteLine($"DB Connection String: {GetConnectionString(dbName)}");
            // services.AddDbContext<AppDbContext>(options =>
            // {
            //     options.UseSqlServer(
            //         GetConnectionString(dbName),
            //         sqlOptions => sqlOptions.EnableRetryOnFailure(
            //             maxRetryCount: 5,
            //             maxRetryDelay: TimeSpan.FromSeconds(10),
            //             errorNumbersToAdd: null
            //         )
            //     );
            // });
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseNpgsql(
                    GetConnectionString(dbName),
                    npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorCodesToAdd: null
                    )
                );
            });

            // Quartz setup
            // services.AddQuartz(q =>
            // {
            //     q.SchedulerName = "EduTrail-Scheduler";
            //     q.SchedulerId = "AUTO";

            //     q.UseSimpleTypeLoader();

            //     q.UsePersistentStore(s =>
            //     {
            //         s.UseClustering();
            //         s.UseJsonSerializer();
            //         s.UsePostgres(postgresOptions =>
            //         {
            //             var connectionString = GetConnectionString(dbName);
            //             postgresOptions.ConnectionString = connectionString;
            //             postgresOptions.TablePrefix = "QRTZ_";
            //         });
            //         s.PerformSchemaValidation = false;
            //     });

            //     q.UseDefaultThreadPool(tp =>
            //     {
            //         tp.MaxConcurrency = 10;
            //     });
            // });

            // services.AddQuartzHostedService(options =>
            // {
            //     options.WaitForJobsToComplete = true;
            // });

            // Register other services, repositories, etc.
            services.AddScoped<ITestRepository, TestRepository>();
            services.AddScoped<ICourseRepository, CourseRepository>();
            services.AddScoped<ITermRepository, TermRepository>();
            services.AddScoped<IQuestionRepository, QuestionRepository>();
            services.AddScoped<IAssessmentRepository, AssessmentRepository>();
            services.AddScoped<IQuestionTypeRepository, QuestionTypeRepository>();
            services.AddScoped<ICourseOfferingRepository, CourseOfferingRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IEnrolementRepository, EnrolementRepository>();
            services.AddScoped<IUserCourseOfferingRepository, UserCourseOfferingRepository>();
            services.AddScoped<ILabRequestRepository, LabRequestRepository>();
            services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
            services.AddScoped<IAuthRepository, AuthRepository>();
            services.AddScoped<IChatRepository, ChatRepository>();
            services.AddScoped<IHelpRequestDashboardRepository, HelpRequestDashboardRepository>();
            services.AddScoped<IFolderRepository, FolderRepository>();
            services.AddScoped<IPostRepository, PostRepository>();
            services.AddScoped<DbQuestionCatalogReader>();
            services.AddScoped<IQuestionCatalogReader>(sp => sp.GetRequiredService<DbQuestionCatalogReader>());
            services.AddScoped<IQuestionCatalogWriter>(sp => sp.GetRequiredService<DbQuestionCatalogReader>());
            services.AddSingleton<IQuestionInstanceStore, InMemoryQuestionInstanceStore>();
            services.AddScoped<IQuestionGrader, QuestionGradingEngine>();
            services.AddSingleton<IQuestionTemplateRenderer, HandlebarsTemplateRenderer>();

            // Register every IQuestionGenerator in this assembly, then the registry over them.
            foreach (var type in typeof(QuestionGeneratorRegistry).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface &&
                            typeof(EduTrail.Application.QuestionCatalog.Generation.IQuestionGenerator).IsAssignableFrom(t)))
            {
                services.AddSingleton(typeof(EduTrail.Application.QuestionCatalog.Generation.IQuestionGenerator), type);
            }
            services.AddSingleton<EduTrail.Application.QuestionCatalog.Generation.IQuestionGeneratorRegistry, QuestionGeneratorRegistry>();
            services.AddScoped<IQuestionScoreStore, QuestionScoreStore>();
            services.AddSingleton<ICodeRunConcurrencyLimiter, CodeRunConcurrencyLimiter>();
            services.AddScoped<AuditInterceptor>();
            return services;
        }
    }
}
