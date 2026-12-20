namespace Bison.Playwright.Tests;

using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

[Collection("BisonServer")]
public class SmokeTests : PageTest
{
	public override BrowserNewContextOptions ContextOptions() =>
		new() { BaseURL = BisonServerFixture.BaseUrl };

	[Fact]
	public async Task LandingPageLoads()
	{
		var response = await Page.GotoAsync("/");

		Assert.NotNull(response);
		Assert.True(response.Ok);
	}
}
