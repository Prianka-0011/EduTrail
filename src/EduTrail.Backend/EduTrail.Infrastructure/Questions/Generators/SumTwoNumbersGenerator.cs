using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/sum-two-numbers/server.py.
    // Five random "a b" -> a+b code test cases, plus a model solution.
    public sealed class SumTwoNumbersGenerator : IQuestionGenerator
    {
        public string Key => "sum-two-numbers";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var cases = new JsonArray();
            string? firstInput = null;

            for (int i = 0; i < 5; i++)
            {
                int a = rng.NextInt(1, 99);
                int b = rng.NextInt(1, 99);
                string input = $"{a} {b}\n";
                firstInput ??= input;
                cases.Add(new JsonObject
                {
                    ["input"] = input,
                    ["expected"] = (a + b).ToString()
                });
            }

            var @params = new JsonObject
            {
                ["prompt"] = "Read two integers from standard input and print their sum.",
                ["sample_input"] = firstInput!.Trim(),
                ["starter_code"] =
                    "#include <iostream>\n" +
                    "using namespace std;\n" +
                    "int main() {\n" +
                    "    // read two integers and print their sum\n" +
                    "    return 0;\n" +
                    "}\n"
            };

            var correctAnswers = new JsonObject
            {
                ["code"] = cases,
                ["solution"] =
                    "#include <iostream>\n" +
                    "using namespace std;\n" +
                    "int main() {\n" +
                    "    int a, b;\n" +
                    "    cin >> a >> b;\n" +
                    "    cout << a + b;\n" +
                    "    return 0;\n" +
                    "}\n"
            };

            return new GeneratedVariant(@params, correctAnswers);
        }
    }
}
