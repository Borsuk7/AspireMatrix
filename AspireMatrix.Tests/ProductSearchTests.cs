using System.Net.Http.Json;
using AspireMatrix.Web.Clients;
using AspireMatrix.Web.Components.Pages;
using Bunit;

namespace AspireMatrix.Tests;

public class ProductSearchTests
{
    [Fact]
    public async Task FilterAndClearUseTheLoadedCatalog() // CAT-01 through CAT-03
    {
        await using var context = new BunitContext();
        using var catalog = new Catalog(
            new ProductDto(Guid.NewGuid(), "Lamp", "Brass base", 15),
            new ProductDto(Guid.NewGuid(), "Chair", "Oak", 30),
            new ProductDto(Guid.NewGuid(), "Brass hook", "Wall mount", 5));
        using var http = RegisterCatalog(context, catalog);
        var page = context.Render<Products>();
        string[] Names() => page.FindAll("tbody tr td:first-child").Select(cell => cell.TextContent).ToArray();

        var search = page.Find("#product-search");
        search.Input("  BrAsS  ");
        Assert.Equal(["Lamp", "Brass hook"], Names());
        search.Input(".*");
        Assert.Empty(Names());
        Assert.Equal("No products match your search.", page.Find("[role=status]").TextContent);
        page.FindAll("button").Single(b => b.TextContent == "Clear").Click();
        Assert.Equal(["Lamp", "Chair", "Brass hook"], Names());
        search.Input("Chair");
        search.Input("   ");
        Assert.Equal(["Lamp", "Chair", "Brass hook"], Names());
        Assert.Equal(1, catalog.Reads);
    }

    [Fact]
    public async Task EmptyCatalogHasItsOwnMessage() // CAT-03
    {
        await using var context = new BunitContext();
        using var catalog = new Catalog();
        using var http = RegisterCatalog(context, catalog);
        var page = context.Render<Products>();
        Assert.Contains("No products yet.", page.Markup);
        Assert.Empty(page.FindAll("tbody tr"));
    }

    [Fact]
    public async Task SearchSurvivesProductCreation() // CAT-04
    {
        await using var context = new BunitContext();
        using var catalog = new Catalog(new ProductDto(Guid.NewGuid(), "Chair", "Oak", 30));
        using var http = RegisterCatalog(context, catalog);
        var page = context.Render<Products>();
        page.Find("#product-search").Input("lamp");
        page.FindAll(".card input")[0].Change("Desk lamp");
        page.FindAll(".card input")[1].Change("Adjustable");
        page.FindAll(".card input")[2].Change("15");
        page.Find(".card button").Click();
        await page.WaitForAssertionAsync(() =>
        {
            Assert.Equal("Desk lamp", Assert.Single(page.FindAll("tbody tr td:first-child")).TextContent);
            Assert.Equal("lamp", page.Find("#product-search").GetAttribute("value"));
        });
        Assert.Equal(2, catalog.Reads);
    }

    private static HttpClient RegisterCatalog(BunitContext context, Catalog catalog)
    {
        var http = new HttpClient(catalog, disposeHandler: false) { BaseAddress = new Uri("https://catalog.test") };
        context.Services.AddSingleton(new CatalogApiClient(http));
        return http;
    }

    private sealed class Catalog(params ProductDto[] seed) : HttpMessageHandler
    {
        private readonly List<ProductDto> _products = [.. seed];
        public int Reads { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("/api/products", request.RequestUri!.AbsolutePath);
            if (request.Method == HttpMethod.Get)
            {
                Reads++;
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(_products) };
            }
            Assert.Equal(HttpMethod.Post, request.Method);
            var item = await request.Content!.ReadFromJsonAsync<CreateProductRequest>(token);
            var product = new ProductDto(Guid.NewGuid(), item!.Name, item.Description, item.Price);
            _products.Add(product);
            return new(HttpStatusCode.Created) { Content = JsonContent.Create(product) };
        }
    }
}
