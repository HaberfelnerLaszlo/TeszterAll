using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

using TeszterLibrary.Model;

using TeszterWeb.Data;
using TeszterWeb.Services;

namespace TeszterTests
{
    /// <summary>
    /// A helyi csoport-nyilvántartás SQLite-fájlban: a web újraindítása (új gyártó, új kapcsolat ugyanahhoz a fájlhoz)
    /// után is megvannak a bejelentkezés nélküli kezdőlapon választható csoportok. Régen memóriában volt, és elveszett.
    /// </summary>
    public class GroupsPersistenceTests : IDisposable
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), "teszter-local-" + Guid.NewGuid().ToString("N") + ".db");

        private IDbContextFactory<TeszterLocalDB> NewFactory()
        {
            var options = new DbContextOptionsBuilder<TeszterLocalDB>().UseSqlite($"Data Source={path}").Options;
            var factory = new PooledDbContextFactory<TeszterLocalDB>(options);
            using var db = factory.CreateDbContext();
            db.Database.EnsureCreated();   // ahogy a Program.cs induláskor
            return factory;
        }

        [Fact]
        public async Task Groups_with_lessons_survive_a_restart()
        {
            var id = Guid.NewGuid();
            var before = new GroupsService(NewFactory());
            var group = new Group(id, "matematika - 8.a első_26-27", "Osztály");
            group.AddMember("tanulo1");
            Assert.True(await before.EnsureGroupAsync(group));
            Assert.True(await before.SetHasLessonsAsync(id));

            var after = new GroupsService(NewFactory());   // „újraindítás”: új gyártó, ugyanaz a fájl

            var saved = Assert.Single(await after.GetGroupsHasLessonsAsync());
            Assert.Equal(id, saved.Id);
            Assert.Equal("matematika - 8.a első_26-27", saved.Name);
            Assert.Equal(["tanulo1"], saved.Members);
        }

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }
}
