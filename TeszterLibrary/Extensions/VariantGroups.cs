using TeszterLibrary.Model;

namespace TeszterLibrary.Extensions
{
    /// <summary>
    /// Variánscsoport (ugyanannak a feladatnak a változatai) a kliensen: a tesztbe a feladat csak egyszer kerülhet,
    /// a tanuló a csoport egyik változatát kapja (a szerver választ).
    /// </summary>
    public static class VariantGroups
    {
        /// <summary>A kérdés (vagy a variánscsoportjának egy tagja) már a tesztben van-e.</summary>
        public static bool IsInTest(Question question, IEnumerable<TestQuestion> testQuestions)
            => testQuestions.Any(t => t.QuestionId == question.Id
                || (question.VariantGroupId is Guid g && t.Question?.VariantGroupId == g));

        /// <summary>A kérdés variánscsoportjának mérete a megadott kérdések között (1, ha nincs csoportja).</summary>
        public static int Count(Question? question, IEnumerable<Question> all)
            => question?.VariantGroupId is Guid g ? Math.Max(1, all.Count(q => q.VariantGroupId == g)) : 1;
    }
}
