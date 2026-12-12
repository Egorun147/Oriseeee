using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.HtmlTemplating.UnitTests;

[TestClass]
public sealed class ConditionsAndLoopsTests
{
    private readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    [TestMethod]
    [DataRow("user.Active", true, "<b>T</b>")]
    [DataRow("user.Active", false, "<b>F</b>")]
    [DataRow("!user.Active", true, "<b>F</b>")]
    [DataRow("!user.Active", false, "<b>T</b>")]
    [DataRow("user.Active == true", true, "<b>T</b>")]
    [DataRow("user.Active == true", false, "<b>F</b>")]
    [DataRow("user.Active == false", true, "<b>F</b>")]
    [DataRow("user.Active == false", false, "<b>T</b>")]
    [DataRow("user.Active != true", true, "<b>F</b>")]
    [DataRow("user.Active != true", false, "<b>T</b>")]
    [DataRow("user.Active != false", true, "<b>T</b>")]
    [DataRow("user.Active != false", false, "<b>F</b>")]
    public void If_BooleanExpression_SelectsExactlyOneBranch(string condition, bool active, string expected)
    {
        var model = new { user = new { Active = active } };
        string template = "$if(" + condition + ")<b>T</b>$else<b>F</b>$endif";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(true, "<p>Виден</p>")]
    [DataRow(false, "")]
    public void If_WithoutElse_OmitsFalseBranch(bool active, string expected)
    {
        string actual = renderer.RenderFromString("$if(Active)<p>Виден</p>$endif", new { Active = active });

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void If_AdjacentBlocks_AreHandledIndependently()
    {
        var model = new { First = true, Second = false };
        const string template = "$if(First)<b>A</b>$else<b>B</b>$endif$if(Second)<i>C</i>$else<i>D</i>$endif";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("<b>A</b><i>D</i>", actual);
    }

    [TestMethod]
    public void If_UnselectedBranch_DoesNotResolveUnknownProperties()
    {
        string actual = renderer.RenderFromString(
            "$if(Active)<b>OK</b>$else${Missing}$endif", new { Active = true });

        Assert.AreEqual("<b>OK</b>", actual);
    }

    [TestMethod]
    public void If_IfInsideIf_SelectsTheMatchingNestedElse()
    {
        var model = new { Outer = true, Inner = false };
        const string template = "$if(Outer)<p>outer:$if(Inner)inner-true$else inner-false$endif</p>$else outer-false$endif";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("<p>outer: inner-false</p>", actual);
    }

    [TestMethod]
    [DataRow("Count")]
    [DataRow("Count == true")]
    [DataRow("Count > 1")]
    public void If_NonBooleanOrUnsupportedCondition_ThrowsArgumentException(string condition)
    {
        var model = new { Count = 2 };

        Assert.Throws<ArgumentException>(() => renderer.RenderFromString(
            "$if(" + condition + ")<p>yes</p>$endif", model));
    }

    [TestMethod]
    public void Foreach_Collection_RendersEveryItemInOrder()
    {
        var model = new { users = new[] { new { Name = "Ваня" }, new { Name = "Петя" } } };
        const string template = "<ul>$foreach(var user in users)<li>${user.Name}</li>$endfor</ul>";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("<ul><li>Ваня</li><li>Петя</li></ul>", actual);
    }

    [TestMethod]
    public void Foreach_LazyEnumerable_WorksWithoutListOrArray()
    {
        var model = new { values = Enumerable.Range(1, 3).Select(value => new { Value = value }) };

        string actual = renderer.RenderFromString(
            "$foreach(var item in values)[${item.Value}]$endfor", model);

        Assert.AreEqual("[1][2][3]", actual);
    }

    [TestMethod]
    public void Foreach_EmptyOrNullCollection_ProducesNoBody()
    {
        var model = new { Empty = Array.Empty<object>(), Missing = (object[]?)null };

        string actual = renderer.RenderFromString(
            "A$foreach(var item in Empty)${item.Name}$endfor B$foreach(var item in Missing)${item.Name}$endfor C", model);

        Assert.AreEqual("A B C", actual);
    }

    [TestMethod]
    [DataRow("текст")]
    [DataRow(42)]
    public void Foreach_StringOrNonCollection_ThrowsArgumentException(object value)
    {
        var model = new { Value = value };

        Assert.Throws<ArgumentException>(() => renderer.RenderFromString(
            "$foreach(var item in Value)${item}$endfor", model));
    }

    [TestMethod]
    public void Foreach_RootPropertiesRemainAccessibleInsideTheLoop()
    {
        var model = new { Title = "Список", users = new[] { new { Name = "Ваня" }, new { Name = "Петя" } } };

        string actual = renderer.RenderFromString(
            "$foreach(var user in users)${Title}:${user.Name};$endfor", model);

        Assert.AreEqual("Список:Ваня;Список:Петя;", actual);
    }

    [TestMethod]
    public void Foreach_NestedLoopWithSameVariable_RestoresOuterVariable()
    {
        var model = new
        {
            groups = new[]
            {
                new { Name = "A", Children = new[] { new { Name = "x" }, new { Name = "y" } } },
                new { Name = "B", Children = new[] { new { Name = "z" } } }
            }
        };
        const string template = "$foreach(var item in groups)${item.Name}[$foreach(var item in item.Children)${item.Name}$endfor]${item.Name};$endfor";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("A[xy]A;B[z]B;", actual);
    }

    [TestMethod]
    public void Foreach_LocalVariable_DoesNotLeakAfterLoop()
    {
        var model = new { users = new[] { new { Name = "Ваня" } } };

        Assert.Throws<ArgumentException>(() => renderer.RenderFromString(
            "$foreach(var item in users)${item.Name}$endfor${item.Name}", model));
    }

    [TestMethod]
    public void Foreach_IfInsideLoop_FiltersItems()
    {
        var model = new
        {
            users = new[] { new { Name = "Ваня", Active = true }, new { Name = "Петя", Active = false } }
        };

        string actual = renderer.RenderFromString(
            "$foreach(var user in users)$if(user.Active)<p>${user.Name}</p>$endif$endfor", model);

        Assert.AreEqual("<p>Ваня</p>", actual);
    }

    [TestMethod]
    [DataRow(true, "<p>Ваня</p><p>Петя</p>")]
    [DataRow(false, "<p>Скрыто</p>")]
    public void If_ForeachInsideCondition_RendersOnlySelectedBranch(bool visible, string expected)
    {
        var model = new { Visible = visible, users = new[] { new { Name = "Ваня" }, new { Name = "Петя" } } };
        const string template = "$if(Visible)$foreach(var user in users)<p>${user.Name}</p>$endfor$else<p>Скрыто</p>$endif";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void MixedBlocks_FiveLevelsOfNesting_KeepConditionsAndLoopScopes()
    {
        var model = new
        {
            Enabled = true,
            groups = new[]
            {
                new
                {
                    Enabled = true,
                    Items = new[] { new { Enabled = true, Name = "A" }, new { Enabled = false, Name = "B" } }
                },
                new
                {
                    Enabled = false,
                    Items = new[] { new { Enabled = true, Name = "C" } }
                }
            }
        };
        const string template = "$if(Enabled)$foreach(var group in groups)$if(group.Enabled)$foreach(var item in group.Items)$if(item.Enabled)${item.Name}$endif$endfor$endif$endfor$endif";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("A", actual);
    }
}
