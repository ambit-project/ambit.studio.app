using App.Files.Testing;

// One server for all tests of this project.
[assembly: AssemblyFixture(typeof(TestDatabase))]
[assembly: AssemblyFixture(typeof(TestStorage))]
