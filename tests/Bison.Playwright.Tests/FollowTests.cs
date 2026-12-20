namespace Bison.Playwright.Tests;

using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

[Collection("BisonServer")]
public class FollowTests : BisonPageTest
{
	private readonly BisonServerFixture _fixture;

	public FollowTests(BisonServerFixture fixture) => _fixture = fixture;

	[Fact]
	public async Task FollowingAnotherUserShowsOnlyTheirObservations()
	{
		await Page.GotoAsync("/obs");
		await RegisterNewUserAsync();

		// Go to some other user's profile page and follow them
		await Page.GotoAsync("/obs/Malcolm%20Janski");
		await Page.GetByRole(AriaRole.Button, new() { Name = "Follow" }).ClickAsync();

		// Go back to the observations page
		await Page.GotoAsync("/obs");
		// Switch to following feed
		await Page.GetByRole(AriaRole.Link, new() { Name = "Following" }).ClickAsync();

		// Ensure that the observations list only contains observations from followed users
		var observations = Page.Locator("#messagelist li");
		// Because of pagination and there only being 10 users we can't check count
		// Instead we check that all observations are from followed users
		var observationCount = await observations.CountAsync();
		for (int i = 0; i < observationCount; i++)
		{
			var observation = observations.Nth(i);
			var author = await observation.Locator("a").First.InnerTextAsync();
			Assert.Equal("Malcolm Janski", author);
		}
	}
}
