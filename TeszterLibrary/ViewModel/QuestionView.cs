using TeszterLibrary.Model;

namespace TeszterLibrary.ViewModel
{
    public class QuestionView
    {
        /// <summary>
        /// A teszt kérdés azonosítója
        /// </summary>
        public int TestQuestionId { get; set; }
        /// <summary>
        /// A kiadott kérdés azonosítója (variánscsoportnál a tanuló változata). Csak az eredmény-nézetben kitöltött.
        /// </summary>
        public Guid? QuestionId { get; set; }
        /// <summary>
        /// Kérdés szövege.
        /// </summary>
        public string QuestionText { get; set; } = string.Empty;
        /// <summary>
        /// A kérdés típusa.
        /// </summary>
        public QuestionType QuestionType { get; set; }
        /// <summary>
        /// Kérdésre kapható pontok. Vagy viszza fele a kérdésre kapott pontok.
        /// </summary>
        public int Score { get; set; }
        /// <summary>
        /// A kérdésre fordítható idő
        /// </summary>
        public int Time { get; set; }
        public List<AnswerView>? Answers { get; set; }
        /// <summary>
        /// Kérhet-e segítséget a tanuló (csak gyakorló tesztben).
        /// </summary>
        public bool HintsAllowed { get; set; }
        /// <summary>
        /// A kérdés szintű segítségek száma (a szövegük csak kérésre jön).
        /// </summary>
        public int HelperCount { get; set; }
        /// <summary>
        /// A már megnyitott segítségek (kérdés szintű és részfeladat), sorrendben. A segítség panel ehhez ad hozzá.
        /// </summary>
        public List<HelperView> OpenedHelpers { get; set; } = new();
        /// <summary>
        /// A tanuló képen csatolja a megoldását (kézi pontozás).
        /// </summary>
        public bool SolutionImage { get; set; }
    }
    /// <summary>
    /// Egy segítség a tanulói és a tanári nézetben.
    /// </summary>
    public record HelperView
    {
        public int Id { get; set; }
        /// <summary>A részfeladat azonosítója (komplex feladatnál), kérdés szintű segítségnél üres.</summary>
        public int? AnswerId { get; set; }
        /// <summary>Sorszám a csoportján belül, 1-től.</summary>
        public int Sequence { get; set; }
        public string Text { get; set; } = string.Empty;
        /// <summary>Mikor nyitotta meg a tanuló (tanári betekintéshez).</summary>
        public DateTime? OpenedAt { get; set; }

        public static HelperView From(AnswerHelper h) => new() { Id = h.Id, AnswerId = h.AnswerId, Sequence = h.Sequence, Text = h.Text };
    }
    public record AnswerView
    {
        public int AnswerId { get; set; }
         /// <summary>
        /// A válasz
        /// </summary>
       public string Text { get; set; } = string.Empty;
        /// <summary>
        /// Megjelölt válasz.
        /// </summary>
        public bool Sign { get; set; } = false;
        /// <summary>
        /// Az adott válasz helyes volt-e.
        /// </summary>
        public bool Result { get; set; } = false;
        /// <summary>
        /// Sorbarendezésnél a sorrend vagy párosításnál a pár száma
        /// </summary>
        public int Sequence { get; set; }
        public int Score { get; set; }
        public string AnswerText { get; set; } = string.Empty;
        /// <summary>
        /// A részfeladathoz kérhető segítségek száma (komplex feladat).
        /// </summary>
        public int HelperCount { get; set; }

    }
}
