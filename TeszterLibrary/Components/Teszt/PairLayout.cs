using TeszterLibrary.Extensions;
using TeszterLibrary.ViewModel;

namespace TeszterLibrary.Components.Teszt
{
	/// <summary>
	/// A párosító feladat állapota és az adatszerződés (a szerver végső pontozása, ResultService, ezt várja):
	/// <list type="bullet">
	/// <item>Egy pár = két válasz azonos tárolt Sequence-szel: egy <b>fix</b> elem (jobb oldal) és egy <b>mozgatható</b>.</item>
	/// <item>Fix elem: <c>Sign = true</c>, <c>Sequence</c> = a mellé tett mozgatható elem AnswerId-ja (0, ha üres).</item>
	/// <item>Mozgatható elem: <c>Sign = false</c>, <c>Sequence</c> = a fix elem AnswerId-ja, amelyhez tették (-1, ha nincs elhelyezve).</item>
	/// </list>
	/// Régen a komponens a párosítást sehová nem írta vissza, így az értékelés a módosítatlan adatot kapta.
	/// </summary>
	public sealed class PairBoard
	{
		internal PairBoard(List<AnswerView> fix, List<AnswerView> movable, Dictionary<int, int?> placement)
		{
			Fixed = fix;
			Movable = movable;
			_placement = placement;
		}

		private readonly Dictionary<int, int?> _placement;

		/// <summary>A sorok fix elemei (jobb oldal), megjelenítési sorrendben.</summary>
		public IReadOnlyList<AnswerView> Fixed { get; }

		/// <summary>Az összes mozgatható elem (keverve).</summary>
		public IReadOnlyList<AnswerView> Movable { get; }

		/// <summary>A fix elem mellé tett mozgatható elem, vagy null.</summary>
		public AnswerView? PlacedAt(int fixedId)
			=> _placement.TryGetValue(fixedId, out var id) && id is int m ? Movable.FirstOrDefault(a => a.AnswerId == m) : null;

		/// <summary>Annak a fix elemnek az azonosítója, amelynél a mozgatható elem van; null, ha a készletben.</summary>
		public int? SlotOf(int movableId)
			=> _placement.FirstOrDefault(p => p.Value == movableId) is { Value: not null } p ? p.Key : null;

		/// <summary>A még el nem helyezett mozgatható elemek (készlet), a keverési sorrendben.</summary>
		public IEnumerable<AnswerView> Pool => Movable.Where(m => SlotOf(m.AnswerId) is null);

		/// <summary>Minden helyen van elem.</summary>
		public bool IsComplete => Fixed.Count > 0 && Fixed.All(f => PlacedAt(f.AnswerId) is not null);

		/// <summary>
		/// A mozgatható elemet a fix elem mellé teszi. Ha ott már van elem, az a mozgatott elem korábbi helyére kerül
		/// (csere), vagy ha az a készletből jött, a készletbe.
		/// </summary>
		public void Place(int movableId, int fixedId)
		{
			if (!_placement.ContainsKey(fixedId) || Movable.All(m => m.AnswerId != movableId)) return;
			var from = SlotOf(movableId);
			if (from == fixedId) return;
			var displaced = _placement[fixedId];
			_placement[fixedId] = movableId;
			if (from is int previous) _placement[previous] = displaced;
			WriteBack();
		}

		/// <summary>A mozgatható elemet visszateszi a készletbe.</summary>
		public void Remove(int movableId)
		{
			if (SlotOf(movableId) is int slot)
			{
				_placement[slot] = null;
				WriteBack();
			}
		}

		/// <summary>Az állapot visszaírása az AnswerView-kba az adatszerződés szerint.</summary>
		public void WriteBack()
		{
			foreach (var f in Fixed)
			{
				f.Sign = true;
				f.Sequence = _placement.TryGetValue(f.AnswerId, out var m) && m is int id ? id : 0;
			}
			foreach (var m in Movable)
			{
				m.Sign = false;
				m.Sequence = SlotOf(m.AnswerId) ?? -1;
			}
		}
	}

	/// <summary>A párosító feladat felépítése és ellenőrzése (tiszta függvények, tesztelhetők).</summary>
	public static class PairLayout
	{
		/// <summary>
		/// Kitöltéshez: a fix elemek és a (keverhető) készlet. Két bemenetet ismer:
		/// <list type="bullet">
		/// <item>Szerveradat (diákteszt): a mozgatható elemek Sequence-e -1 (a szerver elrejti a párt), a fix elemek Sign = true.</item>
		/// <item>Nyers adat (tanári előnézet): minden elemnek valódi Sequence-e van; páronként a Sign (= Right) elem a fix, ha
		/// pontosan egy ilyen van, különben a kisebb azonosítójú (régi adatoknál mindkét tag jelölése azonos).</item>
		/// </list>
		/// Régen a komponens Sequence szerint csoportosított, így diáktesztnél (-1) az összes mozgatható elem egy csoportba
		/// esett, és egyikük fix elemként jelent meg.
		/// </summary>
		public static PairBoard ForPlay(List<AnswerView> answers, bool shuffle = true)
		{
			List<AnswerView> fix, movable;
			if (answers.Any(a => a.Sequence == -1))
			{
				fix = answers.Where(a => a.Sign).ToList();
				movable = answers.Where(a => !a.Sign).ToList();
			}
			else
			{
				fix = new();
				movable = new();
				foreach (var pair in answers.GroupBy(a => a.Sequence).OrderBy(g => g.Key))
				{
					var items = pair.OrderBy(a => a.AnswerId).ToList();
					var marked = items.Where(a => a.Sign).ToList();
					var f = marked.Count == 1 ? marked[0] : items[0];
					fix.Add(f);
					movable.AddRange(items.Where(a => !ReferenceEquals(a, f)));
				}
			}
			if (shuffle && movable.Count > 1) movable.Shuffle();
			var board = new PairBoard(fix, movable, fix.ToDictionary(f => f.AnswerId, _ => (int?)null));
			board.WriteBack();
			return board;
		}

		/// <summary>
		/// Megjelenítéshez az adatszerződés szerinti (beküldött, ellenőrzött vagy tárolt) válaszokból: a fix elem
		/// Sequence-e a mellé tett elem azonosítója. Nem kever, nem módosít.
		/// </summary>
		public static PairBoard FromContract(List<AnswerView> answers)
		{
			var fix = answers.Where(a => a.Sign).ToList();
			var movable = answers.Where(a => !a.Sign).ToList();
			var placement = new Dictionary<int, int?>();
			foreach (var f in fix)
			{
				bool exists = f.Sequence > 0 && movable.Any(m => m.AnswerId == f.Sequence) && !placement.ContainsValue(f.Sequence);
				placement[f.AnswerId] = exists ? f.Sequence : null;
			}
			return new PairBoard(fix, movable, placement);
		}

		/// <summary>
		/// Ellenőrzés az adatszerződés szerint (a tanári előnézethez; a szerver ugyanígy pontoz): egy pár helyes, ha a fix
		/// elem mellé tett elem tárolt Sequence-e megegyezik a fix elemével. A fix elem és a partnere Result-ját állítja.
		/// </summary>
		/// <param name="storedSequence">Az eredeti (tárolt) Sequence válasz-azonosítónként.</param>
		/// <returns>A helyes párok száma.</returns>
		public static int Evaluate(IEnumerable<AnswerView> answers, IReadOnlyDictionary<int, int> storedSequence)
		{
			var list = answers.ToList();
			foreach (var a in list) a.Result = false;
			int good = 0;
			foreach (var f in list.Where(a => a.Sign))
			{
				var partner = list.FirstOrDefault(a => !a.Sign && a.AnswerId == f.Sequence);
				bool ok = partner is not null
					&& storedSequence.TryGetValue(f.AnswerId, out var fs)
					&& storedSequence.TryGetValue(partner.AnswerId, out var ps)
					&& fs == ps;
				f.Result = ok;
				if (partner is not null) partner.Result = ok;
				if (ok) good++;
			}
			return good;
		}
	}
}
