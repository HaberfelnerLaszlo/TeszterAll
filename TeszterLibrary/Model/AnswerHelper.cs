namespace TeszterLibrary.Model
{
    /// <summary>
    /// A kérdéshez tartozó segítség (a tanuló gyakorló tesztben egyenként, sorrendben kérheti).
    /// Kérdés szintű, ha <see cref="AnswerId"/> üres; komplex feladatnál egy részfeladathoz is köthető.
    /// </summary>
    public class AnswerHelper
    {
        public int Id { get; set; }
        /// <summary>
        /// A kérdés azonosítója, melyhez a segítség tartozik.
        /// </summary>
        public Guid QuestionId { get; set; }
        /// <summary>
        /// A részfeladat (válasz) azonosítója; üres = kérdés szintű. Még nem mentett részfeladatnál az ideiglenes
        /// (negatív) azonosító, a szerver mentéskor átírja.
        /// </summary>
        public int? AnswerId { get; set; }
        /// <summary>
        /// A segítség szövege.
        /// </summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// A segítség sorszáma a csoportján belül (kérdés / részfeladat), 1-től.
        /// </summary>
        public int Sequence { get; set; }
        /// <summary>
        /// Javaslat (pl. a mesterséges intelligencia ajánlotta): jóváhagyásig a tanuló nem kapja meg. A szerver a mentéskor
        /// megtartja; jóváhagyni a QuestionServices.ApproveHelpersAsync tud.
        /// </summary>
        public bool IsDraft { get; set; }
    }
}
