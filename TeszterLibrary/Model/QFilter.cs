using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeszterLibrary.Model
{
    public class QFilter
    {
        public string Subject { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string SearchText { get; set; }= string.Empty;
        public QuestionType QType { get; set; } = QuestionType.All;
        public int MinGrade { get; set; } = 1;
        public int MaxGrade { get; set; } = 12;
        /// <summary>Állapot szerinti szűrés (jóváhagyott / piszkozat / képre vár / segítség-javaslattal).</summary>
        public QuestionStateFilter State { get; set; } = QuestionStateFilter.All;
    }
    /// <summary>A kérdésbank „Állapot” szűrője.</summary>
    public enum QuestionStateFilter
    {
        All,
        /// <summary>Jóváhagyott (tesztbe tehető).</summary>
        Approved,
        /// <summary>Piszkozat (pl. az AI készítette, jóváhagyásra vár).</summary>
        Draft,
        /// <summary>Piszkozat, amelybe a tanárnak kell beillesztenie egy képet ([KÉP: …] helyőrző).</summary>
        NeedsImage,
        /// <summary>Jóváhagyásra váró segítség-javaslata van.</summary>
        PendingHelpers,
    }
}
