using System.Text.Json;
using System.Text.Json.Serialization;

namespace Exercism.TestRunner.CSharp;

internal static class TestRunWriter
{
    public static void WriteToFile(this TestRun testRun, string resultsJsonFilePath) =>
        File.WriteAllText(resultsJsonFilePath, testRun.ToJson());

    private static string ToJson(this TestRun testRun) =>
        JsonSerializer.Serialize(testRun, TestRunJsonContext.Default.TestRun).TrimEnd() + Environment.NewLine;
}

// The runner is compiled to native code, where System.Text.Json can't inspect types at run time.
// With this class, the C# compiler generates the code that writes a TestRun as JSON.
[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true,
    Converters = [typeof(TestStatusConverter)])]
[JsonSerializable(typeof(TestRun))]
internal sealed partial class TestRunJsonContext : JsonSerializerContext;

internal sealed class TestStatusConverter() : JsonStringEnumConverter<TestStatus>(JsonNamingPolicy.CamelCase);
