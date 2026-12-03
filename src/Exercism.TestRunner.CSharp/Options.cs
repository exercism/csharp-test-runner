using Humanizer;

namespace Exercism.TestRunner.CSharp;

internal sealed class Options
{
    public string Slug { get; }

    public string InputDirectory { get; }

    public string OutputDirectory { get; }

    public Options(string slug, string inputDirectory, string outputDirectory) =>
        (Slug, InputDirectory, OutputDirectory) = (slug, inputDirectory, outputDirectory);

    public string TestsFilePath => Path.Combine(InputDirectory, $"{Exercise}Tests.cs");
        
    public string ProjectFilePath => Path.Combine(InputDirectory, $"{Exercise}.csproj");
        
    public string AssemblyInfoFilePath => Path.Combine(InputDirectory, "AssemblyInfo.cs");

    public string BuildLogFilePath => Path.Combine(InputDirectory, "msbuild.log");

    public string AssemblyFilePath => Path.Combine(InputDirectory, "bin", "release", "net11.0", $"{Exercise}.dll");

    public string TestResultsFilePath => Path.Combine(InputDirectory, "bin", "release", "net11.0", "tests.xml");

    public string ResultsJsonFilePath => Path.GetFullPath(Path.Combine(OutputDirectory, "results.json"));

    // Work around a regression bug: https://github.com/Humanizr/Humanizer/issues/1668
    private string Exercise => Slug.Pascalize().Replace("-", "");
}