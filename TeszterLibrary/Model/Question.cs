using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeszterLibrary.Model
{
	public class Question
	{
		public Question()
		{
			Id = Guid.Empty;
			Answers = new List<Answer>();
        }
		public Question(string title, string subtitle, string text, int score, int time, int minGrade, int maxGrade, string subject, QuestionType qType, Guid createdBy, string description)
		{
			Id = Guid.Empty;
			Title = title;
			Subtitle = subtitle;
			Text = text;
			Score = score;
			Time = time;
			MinGrade = minGrade;
			MaxGrade = maxGrade;
			Subject = subject;
			QType = qType;
			CreatedBy = createdBy;
			Description = description;
			Answers = new List<Answer>();
        }
 		public Question(int minGrade, int maxGrade, string subject, QuestionType qType, Guid createdBy)
		{
			Id = Guid.Empty;
			MinGrade = minGrade;
			MaxGrade = maxGrade;
			Subject = subject;
			QType = qType;
			CreatedBy = createdBy;
			Answers = new List<Answer>();
        }

        [Required]
        [Key]
		public Guid Id { get; set; }
		[Required, MaxLength(250)]
		public string Title { get; set; } =string.Empty;
		[MaxLength(50)]
		public string Subtitle { get; set; } =string.Empty;
		public string Text { get; set; } =string.Empty;
		[Required, Range(0,100,ErrorMessage ="Csak 0 és 100 közötti érték adható!")]
		public int Score { get; set; }
		public int Time { get; set; }
		[Range(1,12,ErrorMessage ="Csak 1 és 12 közötti érték adható!")]
		public int MinGrade { get; set; }
		[Range(1, 12, ErrorMessage = "Csak 1 és 12 közötti érték adható!")]
		public int MaxGrade { get; set; }
		[MaxLength(50)]
		public string Subject { get; set; } = string.Empty;
		public QuestionType QType { get; set; }
		/// <summary>
		/// Kérdés készítőjének azonosítója.
		/// </summary>
		public Guid CreatedBy { get; set; }
		[NotMapped]
        /// <summary>
        /// A kérdés megjelenéseinek száma
        /// </summary>
        public int ViewCount { get; set; } = 0;
        /// <summary>
        /// Megjegyzés a kérdéshez.
        /// </summary>
        public string Description { get; set; } = String.Empty;
        public List<Answer> Answers { get; set; }
        /// <summary>
        /// A kérdés összes segítője (kérdés szintű: AnswerId üres; részfeladathoz kötött: AnswerId kitöltve).
        /// </summary>
        public List<AnswerHelper> Helpers { get; set; } = new();
        /// <summary>
        /// Jóváhagyott vagy piszkozat (pl. a mesterséges intelligencia az MCP-n át készítette). Piszkozat nem tehető tesztbe;
        /// a szerver a módosításkor megtartja, jóváhagyni csak a QuestionServices.ApproveAsync tud.
        /// </summary>
        public QuestionStatus Status { get; set; } = QuestionStatus.Approved;
        /// <summary>Eredet: üres = kézzel/importtal, „ai” = mesterséges intelligencia (MCP).</summary>
        public string Origin { get; set; } = String.Empty;
        [NotMapped]
        public bool IsDraft => Status == QuestionStatus.Draft;
        /// <summary>
        /// Képre vár: a kérdés, egy válasz vagy segítség szövegében [KÉP: …] helyőrző maradt (az AI nem tudta átrajzolni az
        /// ábrát). Amíg igaz, a kérdés nem hagyható jóvá (a szerver is elutasítja): a tanárnak a szerkesztőben kell
        /// beillesztenie a képet és törölnie a jelölőt. Helyben számolt, így szerkesztés után azonnal frissül.
        /// </summary>
        [NotMapped]
        public bool NeedsImage
            => new[] { Text }.Concat((Answers ?? new()).Select(a => a.Text)).Concat((Helpers ?? new()).Select(h => h.Text))
                .Any(t => !string.IsNullOrEmpty(t) && ImagePlaceholder.IsMatch(t));

        /// <summary>[KÉP: …] vagy [KEP: …] helyőrző (a szerver QuestionValidator.ImagePlaceholder mintája).</summary>
        public static readonly System.Text.RegularExpressions.Regex ImagePlaceholder = new(
            @"\[\s*K[ÉE]P\s*:[^\]]*\]", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        /// <summary>
        /// Variánscsoport: ugyanannak a feladatnak a változatai közös azonosítóval. A tesztben a tanuló a csoport egyik
        /// változatát kapja. Csak a variáns-végpontok változtatják (Variáns készítése / Kivétel a csoportból).
        /// </summary>
        public Guid? VariantGroupId { get; set; }
        /// <summary>
        /// Publikus kérdés: később a közös kérdésbankban más tanárok is láthatják / átvehetik. Alapértelmezés: privát.
        /// </summary>
        public bool IsPublic { get; set; }
        /// <summary>
        /// Megoldás csatolása képpel (számolási feladat): a tanuló képen tölti fel a megoldását, nincs automatikus pontozás.
        /// Csak alapérték: tesztenként a TestQuestion.SolutionImage dönt.
        /// </summary>
        public bool RequiresSolutionImage { get; set; }
	}
	public enum QuestionType {All,SC,MC,TF,Open,Seq,Pair,Comp,Komp }
	/// <summary>A kérdés állapota (a szerver Data.QuestionStatus-ával egyezik).</summary>
	public enum QuestionStatus : byte { Approved = 0, Draft = 1 }
}
