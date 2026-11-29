using System.Globalization;
using System.Text.RegularExpressions;

using TeszterLibrary.Model;
using TeszterLibrary.ViewModel;

namespace TeszterLibrary.Components.Teszt
{
	/// <summary>
	/// A komplex feladat (Komp) ellenőrzése a tanári előnézetben. Ugyanaz a szabály, mint a szerver KompScoring-ja:
	/// kis-nagybetű, szélső és többszörös szóköz, tizedesvessző/-pont nem számít, számoknál az érték (5 = 5,0); üres
	/// helyes válasznál semmi sem jó.
	/// </summary>
	public static partial class KompCheck
	{
		public static string Normalize(string? text)
		{
			if (string.IsNullOrWhiteSpace(text)) return string.Empty;
			var t = Spaces().Replace(text.Trim(), " ").ToLower(CultureInfo.GetCultureInfo("hu-HU"));
			return DecimalComma().Replace(t, "$1.$2");
		}

		public static bool IsRight(string? studentText, string? rightAnswer)
		{
			var right = Normalize(rightAnswer);
			if (right.Length == 0) return false;
			var student = Normalize(studentText);
			if (student == right) return true;
			// Számoknál az érték számít: 5 = 5,0 = 5.00.
			return TryNumber(student, out var s) && TryNumber(right, out var r) && s == r;
		}

		private static bool TryNumber(string normalized, out decimal value)
			=> decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);

		/// <summary>A részfeladatok Result-ját állítja a tárolt helyes válaszok alapján.</summary>
		public static void Evaluate(IEnumerable<AnswerView> answers, IEnumerable<Answer>? stored)
		{
			var byId = (stored ?? []).ToDictionary(a => a.Id);
			foreach (var a in answers)
			{
				a.Result = byId.TryGetValue(a.AnswerId, out var s) && IsRight(a.AnswerText, s.RightAnswer);
			}
		}

		[GeneratedRegex(@"\s+")]
		private static partial Regex Spaces();

		[GeneratedRegex(@"(\d),(\d)")]
		private static partial Regex DecimalComma();
	}
}
