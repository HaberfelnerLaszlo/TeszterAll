namespace TeszterLibrary.ViewModel
{
	public class OperationView
	{
		/// <summary>
		/// A számítás azonosítója
		/// </summary>
		public int OperationId { get; set; } = 1;
		/// <summary>
		/// műveletsor (SVG formátumban mentve)
		/// </summary>
		public string Sequence { get; set; } = string.Empty;
		/// <summary>
		/// A tanuló válasza
		/// </summary>
		public string Result { get; set; } = string.Empty;
		/// <summary>
		/// Törtes feladat: számláló/nevező mezővel kell válaszolni. Feladatonként, mert a gyakorló tesztben keveredhetnek.
		/// </summary>
		public bool IsFraction { get; set; }
		public List<string>? Tipps { get; set; }
		/// <summary>A válasz fajtája: 0 régi, 1 szám, 2 tört, 3 választás (lásd <see cref="Choices"/>).</summary>
		public byte AnswerKind { get; set; }
		/// <summary>Választásnál a lehetőségek (pl. "&lt;", "=", "&gt;"); a feladat " ? " helyén gombokként jelennek meg.</summary>
		public List<string> Choices { get; set; } = new();
		/// <summary>Választós feladat.</summary>
		public bool IsChoice => AnswerKind == 3 && Choices.Count > 0;
	}
}