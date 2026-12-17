using Bison.Domain;
using Bison.Domain.DBObjects;
using Bison.Repository;
using Bison.Service;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

string? envPath = builder.Configuration["BISONDBPATH"];
string dbPath = "../Database/";
if (string.IsNullOrWhiteSpace(envPath))
{
	dbPath = Path.Combine(Path.GetTempPath(), "bison.db");
}
else
{
	dbPath += envPath;
}
Console.WriteLine($"Using database: {Path.GetFullPath(dbPath)}");

// Load database connection via configuration
string connectionString = $"Data Source={dbPath}";

// Add services to the container.
builder.Services.AddDbContext<BisonDbContext>(options =>
	options.UseSqlite(connectionString, b => b.MigrationsAssembly("Bison.Repository"))
);
builder
	.Services.AddDefaultIdentity<User>(options =>
	{
		options.SignIn.RequireConfirmedAccount = false;
		options.User.RequireUniqueEmail = true;
		options.Password.RequiredLength = 6;
		options.Password.RequireDigit = false;
		options.Password.RequireLowercase = false;
		options.Password.RequireUppercase = false;
		options.Password.RequireNonAlphanumeric = false;
	})
	.AddEntityFrameworkStores<BisonDbContext>();

var githubId = builder.Configuration["authentication:github:clientId"];
if (!string.IsNullOrEmpty(githubId))
{
	builder
		.Services.AddAuthentication()
		.AddGitHub(o =>
		{
			o.Scope.Add("user:email");
			o.ClientId = builder.Configuration["authentication:github:clientId"]!;
			o.ClientSecret = builder.Configuration["authentication:github:clientSecret"]!;
		});
}

builder.Services.AddRazorPages();
builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<IObservationService, ObservationService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

// If we are in development, then it is quite annoying for stale auth cookies to be cached, so it just makes sense for them to be validated on every request
if (builder.Environment.IsDevelopment())
{
	builder.Services.Configure<SecurityStampValidatorOptions>(o =>
		o.ValidationInterval = TimeSpan.Zero
	);
}

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
	using (var scope = app.Services.CreateScope())
	{
		var dbContext = scope.ServiceProvider.GetRequiredService<BisonDbContext>();

		// In development we don't care about database persistence, so we just delete it on each run
		// This allows us to make changes to the database schema without having to worry about migrations or data persistence.
		if (app.Environment.IsDevelopment())
		{
			dbContext.Database.EnsureDeleted();
		}

		// Apply the full schema, including the Identity user and author key changes.
		dbContext.Database.Migrate();
		DbInitializer.SeedDatabase(dbContext);
	}
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error");
	// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet(
	"/ob/{id:int}/image",
	(int id, BisonDbContext dbContext) =>
	{
		var image = dbContext
			.Observations.Where(observation => observation.PostId == id)
			.Select(observation => new { observation.Image, observation.ImageContentType })
			.FirstOrDefault();

		if (image?.Image is null || string.IsNullOrWhiteSpace(image.ImageContentType))
			return Results.NotFound();

		return Results.File(image.Image, image.ImageContentType);
	}
);

app.MapRazorPages();

app.Run();

public partial class Program { }
