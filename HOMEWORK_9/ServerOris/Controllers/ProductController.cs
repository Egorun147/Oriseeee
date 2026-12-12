using System.Globalization;
using System.Net;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Models;
using ServerOris.ORM;

namespace ServerOris.Controllers;

[HttpController("product")]
public class ProductController : BaseController
{
    private const string TableName = "Products";
    private readonly IOrmContext orm;

    public ProductController() : this(new OrmContext(Settings.Load().ConnectionString))
    {
    }

    public ProductController(IOrmContext orm)
    {
        this.orm = orm;
    }

    [Get("list")]
    public async Task<IHttpResult> List()
    {
        IReadOnlyList<Product> products = await orm.GetAllAsync<Product>(TableName);

        return Page("Product/List.html", new
        {
            Products = products.OrderBy(p => p.Id).Select(p => new
            {
                p.Id,
                Name = WebUtility.HtmlEncode(p.Name),
                Price = p.Price.ToString(CultureInfo.InvariantCulture)
            }).ToArray()
        });
    }

    [Post("create")]
    public async Task<IHttpResult> Create(string? name, decimal price)
    {
        await orm.InsertAsync(TableName, new Product { Name = name ?? "", Price = price });
        return Redirect("/product/list");
    }

    [Post("update")]
    public async Task<IHttpResult> Update(int id, string? name, decimal price)
    {
        await orm.UpdateAsync(TableName, id, new Product { Name = name ?? "", Price = price });
        return Redirect("/product/list");
    }

    [Post("delete")]
    public async Task<IHttpResult> Delete(int id)
    {
        await orm.DeleteAsync(TableName, id);
        return Redirect("/product/list");
    }
}
