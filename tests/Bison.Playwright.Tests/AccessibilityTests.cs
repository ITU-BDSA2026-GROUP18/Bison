namespace Bison.Playwright.Tests;

using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

[Collection("BisonServer")]
public class AccessibilityTests : BisonPageTest
{
	[Fact]
	public async Task NoAccessibilityViolationsOnObservationsFeed()
	{
		await Page.GotoAsync("/obs");

		// Sign in to ensure all elements are visible
		await RegisterNewUserAsync();

		var axeResults = await Page.RunAxe();
		Assert.Empty(axeResults.Violations);
	}

	[Fact]
	public async Task NoAccessibilityViolationsOnObservation()
	{
		await Page.GotoAsync("/obs");

		// Sign in to ensure all elements are visible
		await RegisterNewUserAsync();
		// Navigate to the observation page after signing in
		await Page.GotoAsync("/ob/1");

		var axeResults = await Page.RunAxe();
		Assert.Empty(axeResults.Violations);
	}

	[Fact]
	public async Task NoAccessibilityViolationsOnUserProfile()
	{
		await Page.GotoAsync("/obs/Malcolm%20Janski");
		var axeResults = await Page.RunAxe();
		Assert.Empty(axeResults.Violations);
	}

	[Fact]
	public async Task NoAccessibilityViolationsOnAbout()
	{
		await Page.GotoAsync("/about");
		var axeResults = await Page.RunAxe();
		Assert.Empty(axeResults.Violations);
	}

	[Fact]
	public async Task NoAccessibilityViolationsOnLogin()
	{
		await Page.GotoAsync("/identity/account/login");
		var axeResults = await Page.RunAxe();
		Assert.Empty(axeResults.Violations);
	}

	[Fact]
	public async Task NoAccessibilityViolationsOnRegister()
	{
		await Page.GotoAsync("/identity/account/register");
		var axeResults = await Page.RunAxe();
		Assert.Empty(axeResults.Violations);
	}
}
