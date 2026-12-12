using Cerberus.Web.Services;

namespace Cerberus.Web.UnitTests;

[TestClass]
public class HeroActionProviderTests
{
    [TestMethod]
    public void RealDataFile_HasSevenHeroesWithFourCards()
    {
        IReadOnlyList<HeroActions> heroes = new JsonHeroActionProvider().GetAll();

        Assert.HasCount(7, heroes);
        Assert.IsTrue(heroes.All(h => h.Cards.Count == 4));
        Assert.IsTrue(heroes.All(h => h.Cards.All(c => c.StartsWith("<article class='ac'"))));
    }

    [TestMethod]
    public void BrokenData_IsSanitized()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, "[{\"Name\":\"X\",\"Color\":\"red;}</style>\",\"Cards\":[\"<article class='ac' onclick='x()'><script>bad()</script>ok</article>\"]}]");

        HeroActions hero = new JsonHeroActionProvider(path).GetAll().Single();
        File.Delete(path);

        Assert.AreEqual("#9aa3ad", hero.Color);
        Assert.AreEqual("<article class='ac'>ok</article>", hero.Cards[0]);
    }

    [TestMethod]
    public void MissingOrInvalidFile_ReturnsEmpty()
    {
        Assert.IsEmpty(new JsonHeroActionProvider("nope.json").GetAll());

        string path = Path.GetTempFileName();
        File.WriteAllText(path, "{ broken");
        Assert.IsEmpty(new JsonHeroActionProvider(path).GetAll());
        File.Delete(path);
    }
}
