namespace Bison.Playwright.Tests;

using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

[Collection("BisonServer")]
public class ObservationTests : BisonPageTest
{
	private static readonly byte[] TinyPng = Convert.FromBase64String(
		"iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII="
	);
	private readonly BisonServerFixture _fixture;

	public ObservationTests(BisonServerFixture fixture) => _fixture = fixture;

	[Fact]
	public async Task LoggedInOutObservationBoxVisible()
	{
		await Page.GotoAsync("/obs");

		// Ensure the observation box is not visible when logged out
		await Expect(Page.Locator("#observation-form")).ToHaveCountAsync(0);

		var (Username, Email, Password) = await RegisterNewUserAsync();

		// Ensure the observation box is visible when logged in
		await Expect(
				Page.GetByRole(AriaRole.Heading, new() { Name = $"What did you see, {Username}?" })
			)
			.ToBeVisibleAsync();
	}

	[Fact]
	public async Task PostedObservationIsStoredForAuthor()
	{
		await Page.GotoAsync("/obs");
		var (Username, Email, Password) = await RegisterNewUserAsync();
		var text = $"Test heron {Guid.NewGuid()}";

		var form = Page.Locator("#observation-form");
		await form.GetByPlaceholder("Describe your observation").FillAsync(text);
		await form.GetByPlaceholder("Taxon id").FillAsync("26");
		await form.GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

		// Ensure the observation appears on the page after submission
		await Expect(Page.Locator("#messagelist").GetByText(text)).ToBeVisibleAsync();

		// Ensure that the observation exists in the database by checking the API endpoint
		await using var db = _fixture.CreateDbContext();
		var obs = await db.Observations.Include(o => o.Author).SingleAsync(o => o.Text == text);

		Assert.Equal(Username, obs.Author.UserName);
		Assert.Equal(26, obs.TaxonId);
	}

	[Fact]
	public async Task PostedObservationWithImageShowsUp()
	{
		await Page.GotoAsync("/obs");
		var (Username, Email, Password) = await RegisterNewUserAsync();
		var text = $"Test heron with image {Guid.NewGuid()}";

		var form = Page.Locator("#observation-form");
		await form.GetByPlaceholder("Describe your observation").FillAsync(text);
		await form.GetByPlaceholder("Taxon id").FillAsync("26");

		// Upload an image file
		await form.Locator("input[type=file]")
			.SetInputFilesAsync(
				new FilePayload
				{
					Name = "heron.png",
					MimeType = "image/png",
					Buffer = TinyPng,
				}
			);

		await form.GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

		// Ensure the observation appears on the page after submission
		await Expect(Page.Locator("#messagelist").GetByText(text)).ToBeVisibleAsync();

		// Ensure that the observation exists in the database by checking the API endpoint
		await using var db = _fixture.CreateDbContext();
		var obs = await db.Observations.Include(o => o.Author).SingleAsync(o => o.Text == text);

		Assert.Equal(Username, obs.Author.UserName);
		Assert.Equal(26, obs.TaxonId);
		Assert.Equal(TinyPng, obs.Image);

		// Locate the image element associated with the observation and check its src attribute
		// Then verify that the image is pointing to the correct path based on the observation's PostId
		var img = Page.Locator("#messagelist li", new() { HasText = text })
			.Locator("img.observation-image");
		await Expect(img).ToHaveAttributeAsync("src", $"/ob/{obs.PostId}/image");

		// Get the src of the image and make an API request to verify that the image is served correctly
		var src = await img.GetAttributeAsync("src");
		var resp = await Page.APIRequest.GetAsync(src!);
		Assert.True(resp.Ok);
		Assert.Equal("image/png", resp.Headers["content-type"]);
		Assert.Equal(TinyPng, await resp.BodyAsync());

		// The browser renders the image by checking if the image has loaded and has a natural width greater than 0
		var width = await img.EvaluateAsync<int>("i => i.complete ? i.naturalWidth : 0");
		Assert.True(width > 0);
	}

	[Fact]
	public async Task FilteringByTaxonShowsOnlyThoseTaxons()
	{
		await Page.GotoAsync("/obs");

		await Page.GetByRole(AriaRole.Textbox, new() { Name = "Filter By TaxonId" })
			.FillAsync("33");
		await Page.GetByRole(AriaRole.Button, new() { Name = "Filter" }).ClickAsync();

		// Get all observations with TaxonId 33 from the database
		await using var db = _fixture.CreateDbContext();
		var taxonObservations = await db.Observations.Where(o => o.TaxonId == 33).ToListAsync();

		// Ensure that all observations displayed have the specified TaxonId
		var observations = Page.Locator("#messagelist li");
		var count = await observations.CountAsync();

		// We can safely assume that the number of observations displayed on the page should match the number of observations in the database with that TaxonId
		// Since there are only 9 of these observations in the seeded data, so we are not capped by pagination.
		Assert.Equal(taxonObservations.Count, count);

		for (int i = 0; i < count; i++)
		{
			// Get the link which contains a href to the observation's detail page, which includes the PostId
			var observationLink = await observations
				.Nth(i)
				.GetByRole(AriaRole.Link, new() { Name = "View Details" })
				.GetAttributeAsync("href");
			var postId = observationLink?.Split("/").LastOrDefault();
			Assert.Contains(taxonObservations, o => o.PostId == int.Parse(postId!));
			Assert.Equal(33, taxonObservations.Single(o => o.PostId == int.Parse(postId!)).TaxonId);
		}
	}
}
