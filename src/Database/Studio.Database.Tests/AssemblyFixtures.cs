// One server for all tests of this project.
[assembly: AssemblyFixture(typeof(TestDatabase))]
// And one with nothing but the templates of the skill.
[assembly: AssemblyFixture(typeof(Studio.Database.Tests.Skill.ShopDatabase))]
