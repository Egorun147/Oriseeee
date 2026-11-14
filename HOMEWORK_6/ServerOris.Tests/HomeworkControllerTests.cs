using ServerOris.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Services;

namespace ServerOris.Tests;

[TestClass]
public sealed class HomeworkControllerTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\t\r\n")]
    [DataRow("@@@")]
    [DataRow("user@@example.test")]
    public void Send_MissingOrInvalidAddress_ReturnsValidationMessage(string? address)
    {
        var controller = new HomeworkController();
        var result = (HtmlResult)controller.Send(address);
        Assert.AreEqual("Укажи корректную почту через ?to=адрес", result.Html);
    }

    [TestMethod]
    public void Send_ValidAddress_UsesEmailService()
    {
        var emailService = new FakeEmailService();
        var controller = new HomeworkController(emailService);

        var result = (HtmlResult)controller.Send("student@example.test");

        Assert.AreEqual("student@example.test", emailService.SentTo);
        Assert.AreEqual("отправлено", result.Html);
    }

    [TestMethod]
    public void Send_InvalidAddress_DoesNotSendEmail()
    {
        var emailService = new FakeEmailService();
        var controller = new HomeworkController(emailService);

        controller.Send("не почта");

        Assert.IsNull(emailService.SentTo);
    }

    [TestMethod]
    public void Info_ReturnsJsonWithGroup()
    {
        var controller = new HomeworkController(new FakeEmailService());

        var result = (JsonResult)controller.Info();

        StringAssert.Contains(result.ToJson(), "\"group\":\"11-541\"");
    }

    private class FakeEmailService : IEmailService
    {
        public string? SentTo { get; private set; }

        public bool IsValidAddress(string? address)
        {
            return address != null && address.Contains('@') && !address.Contains(' ');
        }

        public string SendHomework(string to)
        {
            SentTo = to;
            return "отправлено";
        }
    }
}
