using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Identity.Web.TokenCacheProviders.Distributed;

namespace TeszterWeb.Services
{
    /// <summary>
    /// Fájl alapú IDistributedCache a felhasználók MSAL token-gyorsítótárához (AddDistributedTokenCaches).
    /// Régen a gyorsítótár csak memóriában volt: a web újraindítása / újratelepítése után a hitelesítési süti élt,
    /// de token nem volt hozzá (MSAL "user_null"), és minden API-hívás elhasalt. Így a token túléli az újraindítást.
    ///
    /// Bejegyzésenként egy fájl: [8 bájt abszolút lejárat (UTC tick, 0 = nincs)][8 bájt csúszó lejárat (tick, 0 = nincs)]
    /// [Data Protection-nel titkosított tartalom]. A fájlnév a kulcs SHA-256-ja; az utolsó hozzáférés a fájl
    /// módosítási ideje. Ha a titkosítás kulcsa elveszett (a tartalom nem fejthető vissza), a bejegyzést töröljük, és
    /// gyorsítótár-hiányként kezeljük – ekkor a felhasználó egyszer újra bejelentkezik (lásd ConsentHandlerChallenge).
    /// Egy példányra készült (közös lemezen több példány is működik, de akkor inkább Redis / SQL kell).
    /// </summary>
    public sealed class FileTokenCacheStore : IDistributedCache
    {
        public const string ProtectorPurpose = "TeszterWeb.TokenCache.v1";
        private const int HeaderLength = 16;
        private static readonly TimeSpan PurgeInterval = TimeSpan.FromHours(1);

        private readonly string _directory;
        private readonly IDataProtector _protector;
        private readonly TimeProvider _time;
        private readonly ILogger<FileTokenCacheStore> _logger;
        private readonly SemaphoreSlim _lock = new(1, 1);   // egy folyamaton belül: a Windows nem engedi felülírni a nyitott fájlt
        private DateTimeOffset _lastPurge = DateTimeOffset.MinValue;

        public FileTokenCacheStore(string directory, IDataProtectionProvider dataProtection, TimeProvider time, ILogger<FileTokenCacheStore> logger)
        {
            _directory = directory;
            _protector = dataProtection.CreateProtector(ProtectorPurpose);
            _time = time;
            _logger = logger;
            Directory.CreateDirectory(_directory);
        }

        public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            await _lock.WaitAsync(token);
            try
            {
                var path = PathOf(key);
                var bytes = await ReadAsync(path, token);
                if (bytes is null || IsExpired(path, bytes))
                {
                    Delete(path);
                    return null;
                }
                try
                {
                    var value = _protector.Unprotect(bytes.AsSpan(HeaderLength).ToArray());
                    Touch(path, bytes);
                    return value;
                }
                catch (CryptographicException e)
                {
                    _logger.LogWarning(e, "A token-gyorsítótár egy bejegyzése nem fejthető vissza (elveszett a Data Protection kulcs?); töröljük.");
                    Delete(path);
                    return null;
                }
            }
            finally
            {
                _lock.Release();
            }
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => SetAsync(key, value, options).GetAwaiter().GetResult();

        public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            var now = _time.GetUtcNow();
            var absolute = options.AbsoluteExpiration
                ?? (options.AbsoluteExpirationRelativeToNow is { } relative ? now + relative : null);
            var protectedValue = _protector.Protect(value);
            var bytes = new byte[HeaderLength + protectedValue.Length];
            BinaryPrimitives.WriteInt64LittleEndian(bytes, absolute?.UtcTicks ?? 0);
            BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(8), options.SlidingExpiration?.Ticks ?? 0);
            protectedValue.CopyTo(bytes, HeaderLength);

            await _lock.WaitAsync(token);
            try
            {
                var path = PathOf(key);
                var temp = path + ".tmp";
                await File.WriteAllBytesAsync(temp, bytes, token);
                File.SetLastWriteTimeUtc(temp, now.UtcDateTime);
                File.Move(temp, path, overwrite: true);   // a félbeírt fájlt soha nem olvassuk
                PurgeExpiredIfDue(now);
            }
            finally
            {
                _lock.Release();
            }
        }

        public void Refresh(string key) => RefreshAsync(key).GetAwaiter().GetResult();

        public async Task RefreshAsync(string key, CancellationToken token = default)
        {
            await _lock.WaitAsync(token);
            try
            {
                var path = PathOf(key);
                var bytes = await ReadAsync(path, token);
                if (bytes is null) return;
                if (IsExpired(path, bytes)) Delete(path);
                else Touch(path, bytes);
            }
            finally
            {
                _lock.Release();
            }
        }

        public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

        public async Task RemoveAsync(string key, CancellationToken token = default)
        {
            await _lock.WaitAsync(token);
            try
            {
                Delete(PathOf(key));
            }
            finally
            {
                _lock.Release();
            }
        }

        private string PathOf(string key)
            => Path.Combine(_directory, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))) + ".bin");

        private static async Task<byte[]?> ReadAsync(string path, CancellationToken token)
        {
            try
            {
                var bytes = await File.ReadAllBytesAsync(path, token);
                return bytes.Length >= HeaderLength ? bytes : null;
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }
        }

        private bool IsExpired(string path, ReadOnlySpan<byte> header)
        {
            var now = _time.GetUtcNow().UtcTicks;
            var absolute = BinaryPrimitives.ReadInt64LittleEndian(header);
            var sliding = BinaryPrimitives.ReadInt64LittleEndian(header[8..]);
            if (absolute != 0 && now >= absolute) return true;
            return sliding != 0 && now >= File.GetLastWriteTimeUtc(path).Ticks + sliding;
        }

        // Csúszó lejáratnál a hozzáférés ideje a fájl módosítási ideje.
        private void Touch(string path, ReadOnlySpan<byte> header)
        {
            if (BinaryPrimitives.ReadInt64LittleEndian(header[8..]) == 0) return;
            try
            {
                File.SetLastWriteTimeUtc(path, _time.GetUtcNow().UtcDateTime);
            }
            catch (IOException)
            {
                // nem baj: legfeljebb hamarabb jár le
            }
        }

        private void Delete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException e)
            {
                _logger.LogWarning(e, "Nem törölhető a token-gyorsítótár fájlja: {Path}", path);
            }
        }

        private void PurgeExpiredIfDue(DateTimeOffset now)
        {
            if (now - _lastPurge < PurgeInterval) return;
            _lastPurge = now;
            Span<byte> header = stackalloc byte[HeaderLength];
            foreach (var path in Directory.EnumerateFiles(_directory, "*.bin"))
            {
                try
                {
                    using (var stream = File.OpenRead(path))
                    {
                        if (stream.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false) < HeaderLength) continue;
                    }
                    if (IsExpired(path, header)) Delete(path);
                }
                catch (IOException)
                {
                    // a következő takarításkor újra próbáljuk
                }
            }
        }
    }

    public static class TokenCacheSetup
    {
        /// <summary>
        /// Meddig él egy felhasználó tokengyorsítótára használat nélkül. A hitelesítési süti alapértelmezése is
        /// 14 nap (csúszó); ha a süti tovább élne, a felhasználó a ConsentHandlerChallenge-en át jelentkezik be újra.
        /// </summary>
        public static readonly TimeSpan SlidingExpiration = TimeSpan.FromDays(14);

        /// <summary>
        /// A token-gyorsítótár tartós tárolója. Konfig: TokenCache:Path (alapértelmezés: &lt;ContentRoot&gt;/App_Data/tokencache).
        /// Konténerben a mappa legyen kötet, és a Data Protection kulcsai is legyenek tartósak (különben a süti sem éli túl).
        /// </summary>
        public static IServiceCollection AddFileTokenCacheStore(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
        {
            var configured = configuration["TokenCache:Path"];
            var directory = string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "tokencache")
                : Path.IsPathRooted(configured) ? configured : Path.Combine(environment.ContentRootPath, configured);

            services.AddDataProtection();
            services.TryAddSingleton(TimeProvider.System);
            services.RemoveAll<IDistributedCache>();   // ne a memóriás (AddDistributedMemoryCache) kerüljön a helyére
            services.AddSingleton<IDistributedCache>(sp => new FileTokenCacheStore(
                directory,
                sp.GetRequiredService<IDataProtectionProvider>(),
                sp.GetRequiredService<TimeProvider>(),
                sp.GetRequiredService<ILogger<FileTokenCacheStore>>()));
            services.Configure<MsalDistributedTokenCacheAdapterOptions>(options =>
            {
                options.Encrypt = false;   // a FileTokenCacheStore maga titkosít, és a visszafejthetetlent gyorsítótár-hiánynak veszi
                options.SlidingExpiration = SlidingExpiration;
            });
            return services;
        }
    }
}
