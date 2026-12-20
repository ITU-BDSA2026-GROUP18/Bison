using System.Text.Encodings.Web;
using Bison.Repository;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit.Abstractions;

public class BisonFactory : WebApplicationFactory<Program>
{
	private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Testing");
		builder.ConfigureServices(services =>
		{
			services.RemoveAll<BisonDbContext>();
			services.RemoveAll<DbContextOptions<BisonDbContext>>();
			services.AddDbContext<BisonDbContext>(o =>
				o.UseSqlite($"Data Source={_dbPath}", b => b.MigrationsAssembly("Bison.Repository"))
			);
		});
	}

	protected override IHost CreateHost(IHostBuilder builder)
	{
		var host = base.CreateHost(builder);
		using var scope = host.Services.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<BisonDbContext>();
		db.Database.Migrate();
		DbInitializer.SeedDatabase(db);
		return host;
	}

	public BisonDbContext CreateDbContext() =>
		new(
			new DbContextOptionsBuilder<BisonDbContext>()
				.UseSqlite($"Data Source={_dbPath}")
				.Options
		);

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);
		SqliteConnection.ClearAllPools();
		try
		{
			File.Delete(_dbPath);
		}
		catch { }
	}
}

public class APIUnitTest : IClassFixture<BisonFactory>
{
	private const int PageSize = 32;

	private readonly BisonFactory _factory;
	private readonly HttpClient _client;
	private readonly ITestOutputHelper _output;

	public APIUnitTest(BisonFactory factory, ITestOutputHelper output)
	{
		_factory = factory;
		_client = factory.CreateClient();
		_output = output;
	}

	// Razor HTML-encodes output, so compare against the same encoding
	private static string Html(string s) => HtmlEncoder.Default.Encode(s);

	[Fact]
	public async Task ObsEndpointGetRequestTest()
	{
		var response = await _client.GetAsync("/obs");
		var body = await response.Content.ReadAsStringAsync();
		_output.WriteLine(body);

		response.EnsureSuccessStatusCode();

		using var db = _factory.CreateDbContext();
		var expected = db
			.Observations.Include(o => o.Author)
			.OrderByDescending(o => o.PubDate)
			.Take(PageSize)
			.ToList();
		var oldest = db.Observations.OrderBy(o => o.PubDate).First();

		Assert.Contains($"Showing {expected.Count} observations", body);
		foreach (var obs in expected)
		{
			Assert.Contains(Html(obs.Author.Name), body);
			Assert.Contains(Html(obs.Text), body);
		}
		// Oldest observation is not on page 1
		Assert.DoesNotContain(Html(oldest.Text), body);
	}

	[Fact]
	public async Task AuthorEndpointGetRequestTest()
	{
		const string author = "Luanna Muro";

		var response = await _client.GetAsync($"/obs/{author}");
		var body = await response.Content.ReadAsStringAsync();
		_output.WriteLine(body);

		response.EnsureSuccessStatusCode();

		using var db = _factory.CreateDbContext();
		var expected = db
			.Observations.Where(o => o.Author.Name == author)
			.OrderByDescending(o => o.PubDate)
			.Take(PageSize)
			.ToList();
		var othersTexts = db
			.Observations.Where(o => o.Author.Name != author)
			.Select(o => o.Text)
			.ToList()
			.Except(expected.Select(o => o.Text));

		Assert.NotEmpty(expected);
		Assert.Contains($"Showing {expected.Count} observations", body);
		foreach (var obs in expected)
			Assert.Contains(Html(obs.Text), body);
		foreach (var text in othersTexts)
			Assert.DoesNotContain(Html(text), body);
	}

	//TODO: Add test for /obs/{id} endpoint
	//TODO: Add tests for /obs/?page={page}&taxonId={taxonId} endpoint
}
