using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/file-read-write/server.py.
    // Five random inputs; expected output is "Sum: <s>\nMax: <m>".
    public sealed class FileReadWriteGenerator : IQuestionGenerator
    {
        public string Key => "file-read-write";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var cases = new JsonArray();
            string? firstInput = null;

            for (int c = 0; c < 5; c++)
            {
                int n = rng.NextInt(3, 6);
                var nums = new List<int>();
                for (int i = 0; i < n; i++) nums.Add(rng.NextInt(1, 99));

                string input = $"{n}\n" + string.Join(" ", nums) + "\n";
                string expected = $"Sum: {nums.Sum()}\nMax: {nums.Max()}";
                firstInput ??= input;
                cases.Add(new JsonObject { ["input"] = input, ["expected"] = expected });
            }

            var @params = new JsonObject
            {
                ["prompt"] =
                    "Read an integer N from standard input, then read N integers. " +
                    "Write those N integers to a file named numbers.txt, one integer per line. " +
                    "Then reopen numbers.txt, read the integers back from the file, and print their " +
                    "sum and their maximum.",
                ["sample_input"] = firstInput!.Trim(),
                ["starter_code"] =
                    "#include <iostream>\n" +
                    "#include <fstream>\n" +
                    "using namespace std;\n" +
                    "int main() {\n" +
                    "    // 1) read N, then N integers from standard input\n" +
                    "    // 2) write them to numbers.txt (one integer per line)\n" +
                    "    // 3) reopen numbers.txt and read the integers back\n" +
                    "    // 4) print two lines, exactly:\n" +
                    "    //       Sum: (the sum)\n" +
                    "    //       Max: (the maximum)\n" +
                    "    return 0;\n" +
                    "}\n"
            };

            var correct = new JsonObject
            {
                ["code"] = cases,
                ["solution"] =
                    "#include <iostream>\n" +
                    "#include <fstream>\n" +
                    "using namespace std;\n" +
                    "int main() {\n" +
                    "    int n;\n" +
                    "    cin >> n;\n" +
                    "    ofstream out(\"numbers.txt\");\n" +
                    "    for (int i = 0; i < n; i++) {\n" +
                    "        int x;\n" +
                    "        cin >> x;\n" +
                    "        out << x << \"\\n\";\n" +
                    "    }\n" +
                    "    out.close();\n" +
                    "\n" +
                    "    ifstream in(\"numbers.txt\");\n" +
                    "    int x, sum = 0, mx = -2147483647;\n" +
                    "    while (in >> x) {\n" +
                    "        sum += x;\n" +
                    "        if (x > mx) mx = x;\n" +
                    "    }\n" +
                    "    cout << \"Sum: \" << sum << \"\\n\" << \"Max: \" << mx;\n" +
                    "    return 0;\n" +
                    "}\n"
            };

            return new GeneratedVariant(@params, correct);
        }
    }
}
