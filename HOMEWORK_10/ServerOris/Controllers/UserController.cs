using System.Net;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Models;
using ServerOris.ORM;

namespace ServerOris.Controllers;

[HttpController("user")]
public class UserController : BaseController
{
    private const string TableName = "Users";
    private readonly IOrmContext orm;

    public UserController() : this(new OrmContext(Settings.Load().ConnectionString))
    {
    }

    public UserController(IOrmContext orm)
    {
        this.orm = orm;
    }

    [Get("profile")]
    [Authorize]
    public IHttpResult Profile()
    {
        return Page("User/Profile.html", new { Title = "Личный кабинет" });
    }

    [Get("list")]
    public async Task<IHttpResult> List()
    {
        IReadOnlyList<User> users = await orm.GetAllAsync<User>(TableName);

        return Page("User/List.html", new
        {
            Users = users.OrderBy(u => u.Id).Select(u => new
            {
                u.Id,
                Name = WebUtility.HtmlEncode(u.Name),
                Email = WebUtility.HtmlEncode(u.Email),
                u.Age
            }).ToArray()
        });
    }

    [Get("all")]
    public async Task<IHttpResult> All()
    {
        IReadOnlyList<User> users = await orm.GetAllAsync<User>(TableName);
        return Json(users);
    }

    [Get("info")]
    public async Task<IHttpResult> Info(int id)
    {
        User? user = await orm.GetByIdAsync<User>(TableName, id);
        return Json(user);
    }

    [Post("create")]
    public async Task<IHttpResult> Create(string? name, string? email, int age)
    {
        var user = new User { Name = name ?? "", Email = email ?? "", Age = age };
        await orm.InsertAsync(TableName, user);
        return Redirect("/user/list");
    }

    [Post("update")]
    public async Task<IHttpResult> Update(int id, string? name, string? email, int age)
    {
        var user = new User { Name = name ?? "", Email = email ?? "", Age = age };
        await orm.UpdateAsync(TableName, id, user);
        return Redirect("/user/list");
    }

    [Post("delete")]
    public async Task<IHttpResult> Delete(int id)
    {
        await orm.DeleteAsync(TableName, id);
        return Redirect("/user/list");
    }
}
