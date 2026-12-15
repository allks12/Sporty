using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;

namespace Sporty.E2ETests.Infrastructure;

//Starts the real Sporty app on a free localhost port with an in-memory database so the browser can open it without Postgres or `dotnet run`.
public class SportyServer : WebApplicationFactory<Program>
{
    private readonly string databaseName = $"sporty-playwright-{Guid.NewGuid()}";

    public string BaseUrl { get; }

    public SportyServer()
    {
        UseKestrel(0);
        StartServer();

        var addresses = Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>();
        BaseUrl = addresses.Addresses.First().TrimEnd('/');

        SeedLookupData();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=unused");

        //Outside Development the CSS, Bootstrap and images are not served from the project folders so the browser would get an unstyled page
        builder.UseStaticWebAssets();

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<SportyDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SportyDbContext>>();
            services.AddDbContext<SportyDbContext>(options => options.UseInMemoryDatabase(databaseName));
        });
    }

    //The in-memory database does not load the HasData rows here, so the sports and districts are copied in by hand
    private void SeedLookupData()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SportyDbContext>();

        //HasData is kept only in the design-time model
        var model = db.GetService<IDesignTimeModel>().Model;

        if (!db.Sports.Any())
        {
            db.Sports.AddRange(model.FindEntityType(typeof(Sport))!.GetSeedData().Select(row => new Sport
            {
                SportId = (int)row[nameof(Sport.SportId)]!,
                SportName = (string)row[nameof(Sport.SportName)]!
            }));
        }

        if (!db.Districts.Any())
        {
            db.Districts.AddRange(model.FindEntityType(typeof(District))!.GetSeedData().Select(row => new District
            {
                DistrictId = (int)row[nameof(District.DistrictId)]!,
                DistrictName = (string)row[nameof(District.DistrictName)]!
            }));
        }

        db.SaveChanges();
    }
}
