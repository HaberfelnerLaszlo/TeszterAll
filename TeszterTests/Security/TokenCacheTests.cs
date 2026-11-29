using System.Text;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.TokenCacheProviders.Distributed;

using TeszterTests.Helpers;

using TeszterWeb.Services;

namespace TeszterTests.Security
{
    /// <summary>
    /// A tartós token-gyorsítótár. Régen memóriában volt: a web újraindítása után a süti élt, de token nem volt hozzá
    /// (MSAL "user_null"), és minden API-hívás elhasalt, amíg a felhasználó ki- és be nem jelentkezett.
    /// </summary>
    public sealed class TokenCacheTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "teszter-tokencache-" + Guid.NewGuid().ToString("N"));
        private string CacheDir => Path.Combine(_root, "cache");
        private readonly MovableTime _time = new(DateTimeOffset.Parse("2026-11-29T08:00:00Z"));

        private sealed class MovableTime(DateTimeOffset now) : TimeProvider
        {
            public DateTimeOffset Now { get; set; } = now;
            public override DateTimeOffset GetUtcNow() => Now;
        }

        // Ugyanaz a kulcsgyűrű-mappa = ugyanaz a Data Protection kulcs, mint újraindítás után.
        private FileTokenCacheStore NewStore(string keys = "keys")
            => new(CacheDir, DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(_root, keys))), _time, NullLogger<FileTokenCacheStore>.Instance);

        private static readonly byte[] Token = Encoding.UTF8.GetBytes("""{"RefreshToken":"titkos-frissito-token"}""");
        private static DistributedCacheEntryOptions Sliding(TimeSpan span) => new() { SlidingExpiration = span };

        [Fact]
        public async Task A_cached_token_survives_a_restart()
        {
            await NewStore().SetAsync("oid.tid", Token, Sliding(TimeSpan.FromDays(14)));

            var afterRestart = NewStore();   // új példány, új folyamat helyett

            Assert.Equal(Token, await afterRestart.GetAsync("oid.tid"));
            Assert.Null(await afterRestart.GetAsync("masik.felhasznalo"));
        }

        [Fact]
        public async Task The_file_on_disk_is_encrypted()
        {
            await NewStore().SetAsync("oid.tid", Token, Sliding(TimeSpan.FromDays(14)));

            var file = Assert.Single(Directory.GetFiles(CacheDir));
            var content = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(file));
            Assert.DoesNotContain("titkos-frissito-token", content);
            Assert.DoesNotContain("oid.tid", Path.GetFileName(file));
        }

        [Fact]
        public async Task An_entry_that_cannot_be_decrypted_is_a_cache_miss_and_is_removed()
        {
            await NewStore().SetAsync("oid.tid", Token, Sliding(TimeSpan.FromDays(14)));

            var withLostKeys = NewStore(keys: "uj-kulcsok");

            Assert.Null(await withLostKeys.GetAsync("oid.tid"));      // nem kivétel: a felhasználó egyszer újra bejelentkezik
            Assert.Empty(Directory.GetFiles(CacheDir));
        }

        [Fact]
        public async Task Sliding_expiration_is_extended_by_use_and_ends_without_use()
        {
            var store = NewStore();
            await store.SetAsync("oid.tid", Token, Sliding(TimeSpan.FromDays(14)));

            _time.Now += TimeSpan.FromDays(10);
            Assert.NotNull(await store.GetAsync("oid.tid"));        // használat: újabb 14 nap
            _time.Now += TimeSpan.FromDays(10);
            Assert.NotNull(await NewStore().GetAsync("oid.tid"));   // a hozzáférés ideje is túléli az újraindítást
            _time.Now += TimeSpan.FromDays(15);
            Assert.Null(await store.GetAsync("oid.tid"));
            Assert.Empty(Directory.GetFiles(CacheDir));
        }

        [Fact]
        public async Task Absolute_expiration_and_remove_are_honoured()
        {
            var store = NewStore();
            await store.SetAsync("lejar", Token, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1) });
            await store.SetAsync("torolt", Token, Sliding(TimeSpan.FromDays(1)));

            await store.RemoveAsync("torolt");
            Assert.Null(await store.GetAsync("torolt"));
            Assert.NotNull(await store.GetAsync("lejar"));
            _time.Now += TimeSpan.FromHours(2);
            Assert.Null(await store.GetAsync("lejar"));
        }

        [Fact]
        public async Task Overwriting_an_entry_keeps_only_the_latest_value()
        {
            var store = NewStore();
            await store.SetAsync("oid.tid", Token, Sliding(TimeSpan.FromDays(1)));
            await store.SetAsync("oid.tid", [1, 2, 3], Sliding(TimeSpan.FromDays(1)));

            Assert.Equal([1, 2, 3], await store.GetAsync("oid.tid"));
            Assert.Single(Directory.GetFiles(CacheDir));
        }

        [Fact]
        public void The_web_registers_the_file_store_as_the_msal_l2_cache()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDistributedMemoryCache();   // ha bármi más a memóriásat regisztrálná, akkor is a fájl alapú nyer
            services.AddDistributedTokenCaches();
            var config = new ConfigurationBuilder().AddInMemoryCollection([new("TokenCache:Path", CacheDir)]).Build();
            services.AddFileTokenCacheStore(config, DefaultsProxy.Create<IWebHostEnvironment>());

            using var provider = services.BuildServiceProvider();

            Assert.IsType<FileTokenCacheStore>(provider.GetRequiredService<IDistributedCache>());
            Assert.True(Directory.Exists(CacheDir));   // TokenCache:Path (user-secrets / környezeti változó: TokenCache__Path)
            var options = provider.GetRequiredService<IOptions<MsalDistributedTokenCacheAdapterOptions>>().Value;
            Assert.False(options.Encrypt);   // a tároló maga titkosít
            Assert.Equal(TokenCacheSetup.SlidingExpiration, options.SlidingExpiration);
        }

        public void Dispose()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        }
    }
}
