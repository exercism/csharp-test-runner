using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Exercism.TestRunner.CSharp;

public static class Program
{
    private const int StackSize = 8 * 1024 * 1024;

    public static int Main(string[] args)
    {
        // On Alpine, the native runtime only sees the part of the main thread's stack that is already in use.
        // Roslyn checks the remaining stack before each level of recursion, so on the main thread it would stop
        // with an InsufficientExecutionStackException on a test file with a long chain of string concatenations.
        // A thread that we start ourselves has a stack of a known size.
        var exitCode = 0;
        var thread = new Thread(() => exitCode = Run(args), StackSize);
        thread.Start();
        thread.Join();
        return exitCode;
    }

    private static int Run(string[] args)
    {
        if (args is ["--prepare-shape", var shapeDirectory])
            return InMemoryCompiledTestRunner.PrepareShape(shapeDirectory);

        if (args is not [var slug, var inputDirectory, var outputDirectory])
        {
            Console.Error.WriteLine("usage: Exercism.TestRunner.CSharp <exercise slug> <solution directory> <output directory>");
            return 1;
        }

        CreateTestResults(new Options(slug, inputDirectory, outputDirectory));
        return 0;
    }

    private static void CreateTestResults(Options options)
    {
        Console.WriteLine($"[{DateTimeOffset.UtcNow:u}] Running test runner for '{options.Slug}' solution...");

        var originalSyntaxTree = CSharpSyntaxTree.ParseText(File.ReadAllText(options.TestsFilePath));
        var originalProjectFile = File.ReadAllText(options.ProjectFilePath);

        // Try the in-memory runner first and fallback to the MSBuild one if needed
        var testRun = RunInMemoryCompiledTestRunner(options, originalSyntaxTree, originalProjectFile) ??
                      new MSBuildTestrunner(options, originalSyntaxTree, originalProjectFile).Run();
        testRun.WriteToFile(options.ResultsJsonFilePath);

        Console.WriteLine($"[{DateTimeOffset.UtcNow:u}] Ran test runner for '{options.Slug}' solution");
    }

    // The runner is compiled to native code, which leaves out code that it can't see being used. If Roslyn
    // ever needs such code, it will throw, and MSBuild will run the solution.
    private static TestRun? RunInMemoryCompiledTestRunner(Options options, SyntaxTree originalSyntaxTree, string originalProjectFile)
    {
        try
        {
            return new InMemoryCompiledTestRunner(options, originalSyntaxTree, originalProjectFile).Run();
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Fast path not used: {exception}");
            return null;
        }
    }
}
