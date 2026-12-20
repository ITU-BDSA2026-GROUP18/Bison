namespace Bison.Playwright.Tests;

using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

public abstract class BisonPageTest : PageTest
{
	public override BrowserNewContextOptions ContextOptions() =>
		new() { BaseURL = BisonServerFixture.BaseUrl };

	protected async Task RegisterAsync(
		string username,
		string email,
		string password,
		string? confirmPassword = null
	)
	{
		await Page.GotoAsync("/Identity/Account/Register?returnUrl=%2Fobs");
		await Page.GetByLabel("Username").FillAsync(username);
		await Page.GetByLabel("Email").FillAsync(email);
		await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
		await Page.GetByLabel("Confirm password").FillAsync(confirmPassword ?? password);
		await Page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();
	}

	protected async Task LogInAsync(string email, string password)
	{
		await Page.GotoAsync("/Identity/Account/Login?returnUrl=%2Fobs");
		await Page.GetByLabel("Email").FillAsync(email);
		await Page.GetByLabel("Password").FillAsync(password);
		await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();
	}

	protected async Task LogOutAsync()
	{
		await Page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
	}

	// For tests that just need someone logged in
	protected async Task<(string Username, string Email, string Password)> RegisterNewUserAsync()
	{
		var username = $"testuser-{Guid.NewGuid():N}";
		var email = $"{username}@example.com";
		const string password = "TestPassword123!";
		await RegisterAsync(username, email, password);
		return (username, email, password);
	}
}
