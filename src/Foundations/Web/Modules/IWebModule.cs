namespace Joelitaire.Foundations.Web;

public interface IWebModule
{
    void Add(WebApplicationBuilder builder);
    void Map(WebApplication app);
}
