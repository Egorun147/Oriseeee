using System.Text;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.HtmlTemplating.UnitTests;

[TestClass]
public sealed class FileRenderingTests
{
    private readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
    private readonly string directory = Path.Combine(
        Path.GetTempPath(), "MiniTemplateEngine.Tests", Guid.NewGuid().ToString("N"));

    [TestInitialize]
    public void CreateTestDirectory()
    {
        Directory.CreateDirectory(directory);
    }

    [TestCleanup]
    public void RemoveTestDirectory()
    {
        string fullPath = Path.GetFullPath(directory);
        string allowedRoot = Path.Combine(Path.GetFullPath(Path.GetTempPath()), "MiniTemplateEngine.Tests")
                             + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Удаление вне собственной временной папки запрещено.");
        }

        if (Directory.Exists(fullPath))
        {
            Directory.Delete(fullPath, recursive: true);
        }
    }

    [TestMethod]
    public void RenderFromFile_Utf8Template_ReturnsRenderedHtml()
    {
        string input = Path.Combine(directory, "шаблон.html");
        File.WriteAllText(input, "<p>Привет, ${user.Name}! Цена: ${user.Price} ₽</p>", Encoding.UTF8);
        var model = new { user = new { Name = "Егор", Price = 12.5m } };

        string actual = renderer.RenderFromFile(input, model);

        Assert.AreEqual("<p>Привет, Егор! Цена: 12.5 ₽</p>", actual);
    }

    [TestMethod]
    public void RenderToFile_ReplacesExistingOutputAndReturnsItsContents()
    {
        string input = Path.Combine(directory, "template.html");
        string output = Path.Combine(directory, "результат.html");
        File.WriteAllText(input, "$if(Visible)<p>${Name}</p>$else<p>Скрыто</p>$endif", Encoding.UTF8);
        File.WriteAllText(output, "Старое содержимое", Encoding.UTF8);
        var model = new { Visible = true, Name = "Казань" };

        string actual = renderer.RenderToFile(input, output, model);

        const string expected = "<p>Казань</p>";
        Assert.AreEqual(expected, actual);
        Assert.AreEqual(expected, File.ReadAllText(output, Encoding.UTF8));
    }

    [TestMethod]
    public void RenderFromFile_MissingInput_ThrowsFileNotFoundException()
    {
        string input = Path.Combine(directory, "missing.html");

        Assert.Throws<FileNotFoundException>(() => renderer.RenderFromFile(input, new { Name = "Ваня" }));
    }

    [TestMethod]
    public void RenderToFile_MissingInput_DoesNotCreateOutput()
    {
        string input = Path.Combine(directory, "missing.html");
        string output = Path.Combine(directory, "result.html");

        Assert.Throws<FileNotFoundException>(() => renderer.RenderToFile(input, output, new { Name = "Ваня" }));
        Assert.IsFalse(File.Exists(output));
    }

    [TestMethod]
    public void RenderFromFile_NullPath_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => renderer.RenderFromFile(null!, new { Name = "Ваня" }));
    }

    [TestMethod]
    public void RenderFromFile_NullModel_ThrowsArgumentNullException()
    {
        string input = Path.Combine(directory, "template.html");
        File.WriteAllText(input, "${Name}", Encoding.UTF8);

        Assert.Throws<ArgumentNullException>(() => renderer.RenderFromFile(input, null!));
    }

    [TestMethod]
    public void RenderToFile_NullInputPath_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => renderer.RenderToFile(
            null!, Path.Combine(directory, "result.html"), new { Name = "Ваня" }));
    }

    [TestMethod]
    public void RenderToFile_NullOutputPath_ThrowsArgumentNullException()
    {
        string input = Path.Combine(directory, "template.html");
        File.WriteAllText(input, "${Name}", Encoding.UTF8);

        Assert.Throws<ArgumentNullException>(() => renderer.RenderToFile(input, null!, new { Name = "Ваня" }));
    }

    [TestMethod]
    public void RenderToFile_NullModel_ThrowsArgumentNullException()
    {
        string input = Path.Combine(directory, "template.html");
        File.WriteAllText(input, "${Name}", Encoding.UTF8);

        Assert.Throws<ArgumentNullException>(() => renderer.RenderToFile(
            input, Path.Combine(directory, "result.html"), null!));
    }
}
