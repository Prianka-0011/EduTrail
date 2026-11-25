using System.Net;
using System.Text;
using EduTrail.Application.QuestionCatalog;
using EduTrail.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EduTrail.Tests;

public class Judge0CodeRunnerClientTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _json;
        public int Calls { get; private set; }
        public StubHandler(string json) => _json = json;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json)
            });
        }
    }

    private static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

    private static string Judge0Json(int statusId, string? stdout = null, string? compileOutput = null, int exitCode = 0)
    {
        string Field(string? v) => v is null ? "null" : $"\"{B64(v)}\"";
        return $$"""
        { "stdout": {{Field(stdout)}}, "stderr": null, "compile_output": {{Field(compileOutput)}},
          "status": { "id": {{statusId}}, "description": "x" }, "exit_code": {{exitCode}} }
        """;
    }

    private static Judge0CodeRunnerClient Make(string json)
    {
        var http = new HttpClient(new StubHandler(json)) { BaseAddress = new Uri("http://judge0.test") };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Judge0:LanguageIds:cpp"] = "54" })
            .Build();
        return new Judge0CodeRunnerClient(http, config);
    }

    [Fact]
    public async Task Grade_AllAccepted_ReturnsCompiledAllPassed()
    {
        var client = Make(Judge0Json(statusId: 3, stdout: "3"));
        var tests = new List<CodeTestCase> { new("1 2\n", "3"), new("4 5\n", "9") };

        var result = await client.GradeAsync("cpp", "code", tests);

        Assert.True(result.Compiled);
        Assert.Equal(2, result.Results.Count);
        Assert.All(result.Results, r => Assert.True(r.Passed));
    }

    [Fact]
    public async Task Grade_CompilationError_ReturnsNotCompiled()
    {
        var client = Make(Judge0Json(statusId: 6, compileOutput: "main.cpp:1:1: error: boom\nsecond line"));

        var result = await client.GradeAsync("cpp", "bad", new List<CodeTestCase> { new("", "") });

        Assert.False(result.Compiled);
        Assert.Contains("error: boom", result.CompileOutput);
    }

    [Fact]
    public async Task Grade_WrongOutput_ReturnsPassedFalse()
    {
        var client = Make(Judge0Json(statusId: 4, stdout: "999"));

        var result = await client.GradeAsync("cpp", "code", new List<CodeTestCase> { new("1 2\n", "3") });

        Assert.True(result.Compiled);
        Assert.False(result.Results[0].Passed);
    }

    [Fact]
    public async Task Run_MapsStdoutAndExit()
    {
        var client = Make(Judge0Json(statusId: 3, stdout: "hello", exitCode: 0));

        var result = await client.RunAsync("cpp", "code", "stdin");

        Assert.True(result.Compiled);
        Assert.Equal("hello", result.Stdout);
        Assert.Equal(0, result.ExitCode);
    }
}
