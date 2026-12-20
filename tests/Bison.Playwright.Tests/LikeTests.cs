namespace Bison.Playwright.Tests;

using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

[Collection("BisonServer")]
public class LikeTests : BisonPageTest
{
	private readonly BisonServerFixture _fixture;

	public LikeTests(BisonServerFixture fixture) => _fixture = fixture;

	[Fact]
	public async Task LikingAndUnlikingAnObservationIsStoredAndVisible()
	{
		await Page.GotoAsync("/obs");
		var (Username, Email, Password) = await RegisterNewUserAsync();

		// Get the first observation on the page
		var observation = Page.Locator("#messagelist li").First;

		// Get the like button and the like count
		var likeButton = observation.GetByRole(AriaRole.Button, new() { Name = "Like" });
		var likeCount = observation.Locator(".like-count");
		var initialLikeCount = int.Parse(await likeCount.InnerTextAsync());

		Assert.NotNull(likeCount);

		// Like the observation and ensure the like count is updated on the page
		await likeButton.ClickAsync();
		await Expect(likeCount).ToHaveTextAsync((initialLikeCount + 1).ToString());

		var observationDetails = await observation
			.GetByRole(AriaRole.Link, new() { Name = "View Details" })
			.GetAttributeAsync("href");
		var postId = observationDetails?.Split("/").LastOrDefault();

		// Ensure that the like exists in the database by checking the API endpoint
		await using var db = _fixture.CreateDbContext();
		var like = await db
			.ObservationLikes.Include(l => l.User)
			.Include(l => l.Observation)
			.SingleAsync(l => l.ObservationId.ToString() == postId && l.User.UserName == Username);

		Assert.NotNull(like);

		// Reload the page to ensure the like is persisted
		await Page.ReloadAsync();
		await Expect(likeCount).ToHaveTextAsync((initialLikeCount + 1).ToString());

		// Unlike the observation and ensure the like count is updated on the page
		await likeButton.ClickAsync();
		await Expect(likeCount).ToHaveTextAsync(initialLikeCount.ToString());

		// Ensure that the like is removed from the database by checking the API endpoint
		var likeAfterUnlike = await db
			.ObservationLikes.Include(l => l.User)
			.Include(l => l.Observation)
			.SingleOrDefaultAsync(l =>
				l.ObservationId.ToString() == postId && l.User.UserName == Username
			);

		Assert.Null(likeAfterUnlike);
	}

	[Fact]
	public async Task LikingAnObservationRequiresLogin()
	{
		await Page.GotoAsync("/obs");

		// Get the first observation on the page
		var observation = Page.Locator("#messagelist li").First;

		// Get the like button
		var likeButton = observation.GetByRole(AriaRole.Button, new() { Name = "Like" });

		// Click the like button and ensure the user is redirected to the login page
		await likeButton.ClickAsync();
		await Expect(Page).ToHaveURLAsync("/Identity/Account/Login?returnUrl=%2Fobs");
	}
}
