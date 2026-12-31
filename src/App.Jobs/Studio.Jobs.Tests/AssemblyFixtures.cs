using App.Files.Testing;

// One server of each kind for all tests of this project.
[assembly: AssemblyFixture(typeof(TestDatabase))]
[assembly: AssemblyFixture(typeof(TestBroker))]
[assembly: AssemblyFixture(typeof(TestStorage))]
[assembly: AssemblyFixture(typeof(TestPdf))]
[assembly: AssemblyFixture(typeof(TestMail))]
