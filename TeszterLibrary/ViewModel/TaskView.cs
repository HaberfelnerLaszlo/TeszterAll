namespace TeszterLibrary.ViewModel
{
	public class TaskView
	{
		/// <summary>
		/// A feladat azonosító kód
		/// </summary>
		public int TaskId { get; set; }
		/// <summary>
		/// A feladat leírása
		/// </summary>
		public string Title { get; set; }=string.Empty;
		/// <summary>
		/// A számítások listája elvileg MaxCount db
		/// </summary>
		public List<OperationView> Operations { get; set; } = null!;
		public byte MinCount { get; set; }
		public byte MaxCount { get; set; }
		public byte WrongCount { get; set; }
		public byte WrongPercent { get; set; }
		public int Time { get; set; }
		/// <summary>
		/// Tört értéket vár a program
		/// </summary>
		public bool IsFraction { get; set; }
		/// <summary>Visszalépés után dupla mennyiséggel jön a lecke.</summary>
		public bool IsDoubled { get; set; }
		/// <summary>Hányszor lépett vissza erről a leckéről.</summary>
		public byte BackCount { get; set; }
		/// <summary>A téma segítségei (visszalépés után; üres, ha nincs).</summary>
		public List<TopicHelperView> Helpers { get; set; } = new();
		/// <summary>Kötelező megnézni a segítséget: amíg az elsőt meg nem nyitotta, nincs feladat (Operations üres).</summary>
		public bool HelpRequired { get; set; }
		/// <summary>A tanár lezárta a leckesort.</summary>
		public bool ChainClosed { get; set; }
	}
}
