using System.Net;
using System.Reflection;
using System.Text.Json;

using Bunit;

using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using NPOI.XSSF.UserModel;

using TeszterLibrary.Components;
using TeszterLibrary.Extensions;
using TeszterLibrary.Services;

using TeszterTests.Helpers;

namespace TeszterTests.Components
{
	/// <summary>
	/// Excel-import: munkalaponként minden sor kérdése mentődik (régen csak az utolsó), egy hibás sor nem tiltja le a többit,
	/// a nyílt kérdés elvárt válasza a RightAnswer-be kerül.
	/// </summary>
	public class UploadQuestionTests : BunitContext
	{
		private readonly StubHttpHandler _http = new();

		public UploadQuestionTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
			Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ApiUrl"] = "https://api.test",
				["TeszterApi:BaseUrl"] = "api://abc",
				["TeszterApi:Scopes:0"] = "access_as_user",
			}).Build());
			Services.AddTeszterApiClients();
			Services.AddHttpClient(TeszterApiService.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => _http);
			Services.AddScoped(_ => FakeAuthorizationHeaderProvider.Create("tok"));
			Services.AddScoped<QuestionServices>();
			Services.AddScoped<SubjectServices>();
			Services.AddSingleton(ToastRecorder.Create(out _));

			_http.Respond = request => request.RequestUri!.AbsolutePath switch
			{
				// A mentett kérdés visszhangja (a szerver a mentett kérdést adja vissza).
				"/Question" => StubHttpHandler.Json(HttpStatusCode.OK, request.Content!.ReadAsStringAsync().Result),
				"/Subject" => StubHttpHandler.Json(HttpStatusCode.OK, """{"id":1,"name":"Matematika"}"""),
				var p when p.StartsWith("/Subject/Exits/") => StubHttpHandler.Json(HttpStatusCode.OK, "true"),
				_ => StubHttpHandler.Json(HttpStatusCode.NotFound, null),
			};
		}

		private static byte[] Workbook()
		{
			var wb = new XSSFWorkbook();
			var sc = wb.CreateSheet("SC");
			Row(sc, 0, "Cím", "Al", "Szöveg", "Pont", "Idő", "Min", "Max", "Tantárgy", "Helyes", "Rossz");
			for (var i = 1; i <= 3; i++) Row(sc, i, "Törtek", "", $"Kérdés {i}", 2, 30, 5, 6, "Matematika", "jó", "rossz");
			// Hibás sor (hiányzik a kérdés szövege) a többi előtt: ne tiltsa le a későbbieket.
			Row(sc, 4, "Törtek", "", "", 2, 30, 5, 6, "Matematika", "jó", "rossz");
			Row(sc, 5, "Törtek", "", "Kérdés 5", 2, 30, 5, 6, "Matematika", "jó", "rossz");

			var open = wb.CreateSheet("Open");
			Row(open, 0, "Cím", "Al", "Szöveg", "Pont", "Idő", "Min", "Max", "Tantárgy", "Válasz");
			Row(open, 1, "Törtek", "", "Mennyi 1/2 + 1/2?", 1, 30, 5, 6, "Matematika", "1");
			Row(open, 2, "Törtek", "", "Mennyi 1/4 + 1/4?", 1, 30, 5, 6, "Matematika", "1/2");

			using var ms = new MemoryStream();
			wb.Write(ms);
			return ms.ToArray();
		}

		private static void Row(NPOI.SS.UserModel.ISheet sheet, int index, params object[] cells)
		{
			var row = sheet.CreateRow(index);
			for (var i = 0; i < cells.Length; i++)
			{
				var cell = row.CreateCell(i);
				if (cells[i] is int n) cell.SetCellValue(n);
				else cell.SetCellValue((string)cells[i]);
			}
		}

		[Fact]
		public async Task Every_row_of_every_sheet_is_saved()
		{
			var cut = Render<UploadQuestion>(p => p.Add(c => c.UserId, Guid.NewGuid().ToString()));
			var method = typeof(UploadQuestion).GetMethod("GetDataFromExcel", BindingFlags.NonPublic | BindingFlags.Instance)!;
			await cut.InvokeAsync(() => (Task<bool>)method.Invoke(cut.Instance, [new FakeFile(Workbook())])!);

			var posted = _http.Requests.Where(r => r.Method == "POST" && r.Uri.EndsWith("/Question"))
				.Select(r => JsonDocument.Parse(r.Body).RootElement).ToList();
			Assert.Equal(["Kérdés 1", "Kérdés 2", "Kérdés 3", "Kérdés 5", "Mennyi 1/2 + 1/2?", "Mennyi 1/4 + 1/4?"],
				posted.Select(q => q.GetProperty("text").GetString()));
			Assert.Equal(6, posted.Select(q => q.GetProperty("id").GetString()).Distinct().Count());

			// Minden kérdés a saját válaszaival (az SC-nél a sorszám soronként 1-től indul).
			var first = posted[0].GetProperty("answers").EnumerateArray().ToList();
			Assert.Equal([1, 2], first.Select(a => a.GetProperty("sequence").GetInt32()));
			Assert.Equal([1, 2], posted[3].GetProperty("answers").EnumerateArray().Select(a => a.GetProperty("sequence").GetInt32()));
			var open = posted[5].GetProperty("answers").EnumerateArray().Single();
			Assert.Equal("1/2", open.GetProperty("rightAnswer").GetString());

			var counts = typeof(UploadQuestion).GetField("saved", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance);
			Assert.Equal(6, counts);
			Assert.Equal(1, typeof(UploadQuestion).GetField("failed", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance));
		}

		private sealed class FakeFile(byte[] content) : IBrowserFile
		{
			public string Name => "kerdesek.xlsx";
			public DateTimeOffset LastModified => DateTimeOffset.Now;
			public long Size => content.Length;
			public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
			public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream(content);
		}
	}
}
