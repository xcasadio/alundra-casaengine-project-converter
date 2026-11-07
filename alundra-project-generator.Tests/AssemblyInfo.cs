using Xunit;

// CliOptions writes its error messages to the process-wide Console.Error, which some tests redirect;
// tests that touch it must not run concurrently.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
