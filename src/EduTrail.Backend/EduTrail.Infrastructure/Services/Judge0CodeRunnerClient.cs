using System.Text;
using System.Text.Json;
using EduTrail.Application.QuestionCatalog;
using Microsoft.Extensions.Configuration;

namespace EduTrail.Infrastructure.Services
{
    // Compiles and runs student code through the Judge0 API (https://judge0.com),
    // replacing the former Docker code-runner. Implements the unchanged ICodeRunnerClient
    // so the grading engine is untouched. Base URL and any auth header are configured on
    // the HttpClient at registration time.
    public class Judge0CodeRunnerClient : ICodeRunnerClient
    {
        // Judge0 submission status ids.
        private const int Accepted = 3;
        private const int CompilationError = 6;
        private const int TimeLimitExceeded = 5;

        private static readonly Dictionary<string, int> DefaultLanguageIds = new(StringComparer.OrdinalIgnoreCase)
        {
            ["cpp"] = 54,   // C++ (GCC 9.2.0)
            ["c"] = 50,     // C (GCC 9.2.0)
            ["python"] = 71,
            ["java"] = 62,
        };

        private readonly HttpClient _http;
        private readonly Dictionary<string, int> _languageIds;
        private readonly string? _cpuTimeLimit;
        private readonly string? _memoryLimit;

        public Judge0CodeRunnerClient(HttpClient http, IConfiguration config)
        {
            _http = http;

            _languageIds = new Dictionary<string, int>(DefaultLanguageIds, StringComparer.OrdinalIgnoreCase);
            foreach (var child in config.GetSection("Judge0:LanguageIds").GetChildren())
                if (int.TryParse(child.Value, out var id))
                    _languageIds[child.Key] = id;

            _cpuTimeLimit = config["Judge0:CpuTimeLimit"];
            _memoryLimit = config["Judge0:MemoryLimit"];
        }

        public async Task<RunCodeResult> RunAsync(string language, string code, string stdin)
        {
            var r = await SubmitAsync(language, code, stdin, expectedOutput: null);
            return new RunCodeResult(
                Compiled: r.StatusId != CompilationError,
                CompileOutput: r.CompileOutput,
                Stdout: r.Stdout,
                Stderr: r.Stderr,
                TimedOut: r.StatusId == TimeLimitExceeded,
                ExitCode: r.ExitCode);
        }

        public async Task<GradeCodeResult> GradeAsync(string language, string code, IReadOnlyList<CodeTestCase> tests)
        {
            var results = new List<CodeCaseResult>();

            foreach (var test in tests)
            {
                var r = await SubmitAsync(language, code, test.Input, test.Expected);

                // A compile error fails the whole submission — report it once.
                if (r.StatusId == CompilationError)
                    return new GradeCodeResult(false, r.CompileOutput, new List<CodeCaseResult>());

                results.Add(new CodeCaseResult(Passed: r.StatusId == Accepted, Stdout: r.Stdout));
            }

            return new GradeCodeResult(true, string.Empty, results);
        }

        private async Task<Judge0Result> SubmitAsync(string language, string code, string stdin, string? expectedOutput)
        {
            var languageId = _languageIds.TryGetValue(language, out var id) ? id : _languageIds["cpp"];

            var payload = new Dictionary<string, object?>
            {
                ["source_code"] = B64(code),
                ["language_id"] = languageId,
                ["stdin"] = B64(stdin),
            };
            if (expectedOutput is not null) payload["expected_output"] = B64(expectedOutput);
            if (!string.IsNullOrWhiteSpace(_cpuTimeLimit) && float.TryParse(_cpuTimeLimit, out var cpu)) payload["cpu_time_limit"] = cpu;
            if (!string.IsNullOrWhiteSpace(_memoryLimit) && int.TryParse(_memoryLimit, out var mem)) payload["memory_limit"] = mem;

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _http.PostAsync("submissions?base64_encoded=true&wait=true", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Judge0 error ({(int)response.StatusCode}): {error}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            int statusId = root.TryGetProperty("status", out var st) && st.TryGetProperty("id", out var sid)
                ? sid.GetInt32() : 0;
            int exitCode = root.TryGetProperty("exit_code", out var ec) && ec.ValueKind == JsonValueKind.Number
                ? ec.GetInt32() : 0;

            return new Judge0Result(
                statusId,
                DecodeB64(root, "stdout"),
                DecodeB64(root, "stderr"),
                DecodeB64(root, "compile_output"),
                exitCode);
        }

        private static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? string.Empty));

        private static string DecodeB64(JsonElement root, string prop)
        {
            if (!root.TryGetProperty(prop, out var el) || el.ValueKind != JsonValueKind.String) return string.Empty;
            var raw = el.GetString();
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(raw)); }
            catch (FormatException) { return raw; }
        }

        private readonly record struct Judge0Result(int StatusId, string Stdout, string Stderr, string CompileOutput, int ExitCode);
    }
}
