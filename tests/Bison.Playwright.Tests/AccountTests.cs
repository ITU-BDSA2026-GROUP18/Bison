namespace Bison.Playwright.Tests;

using Microsoft.Playwright;

[Collection("BisonServer")]
public class AccountTests : BisonPageTest
{
	[Fact]
	public async Task SigningUpAndInFlow()
	{
		await Page.GotoAsync("/");

		var signUpLink = Page.GetByRole(AriaRole.Link, new() { Name = "Register" });
		await signUpLink.ClickAsync();

		await Expect(Page).ToHaveURLAsync("/Identity/Account/Register?returnUrl=%2Fobs");

		var username = $"testuser-{Guid.NewGuid():N}";
		var email = $"testuser{Guid.NewGuid()}@example.com";
		var password = "TestPassword123!";

		await RegisterAsync(username, email, password);
		await LogOutAsync();

		// We can ensure we are logged out because otherwise this link would not be visible
		var signInLink = Page.GetByRole(AriaRole.Link, new() { Name = "Log in" });
		await signInLink.ClickAsync();

		await Expect(Page).ToHaveURLAsync("/Identity/Account/Login?returnUrl=%2Fobs");

		await LogInAsync(email, password);

		await Expect(Page).ToHaveURLAsync("/obs");
		await Expect(Page.GetByText($"Signed in as {username}")).ToBeVisibleAsync();
	}

	[Fact]
	public async Task InvalidLoginShowsErrorMessage()
	{
		var username = $"testuser-{Guid.NewGuid():N}";
		var email = $"testuser{Guid.NewGuid()}@example.com";
		var password = "TestPassword123!";

		await RegisterAsync(username, email, password);
		await LogOutAsync();

		await LogInAsync(email, "WrongPassword123!");

		await Expect(Page.GetByText("Invalid login attempt.")).ToBeVisibleAsync();
	}

	[Fact]
	public async Task InvalidEmailRegistrationShowsErrorMessage()
	{
		var username = $"testuser-{Guid.NewGuid():N}";
		var email = "invalid-email-format";
		var password = "TestPassword123!";

		await RegisterAsync(username, email, password);

		await Expect(Page.GetByText("The Email field is not a valid e-mail address."))
			.ToBeVisibleAsync();
	}

	[Fact]
	public async Task PasswordsMustMatchRegistrationShowsErrorMessage()
	{
		var username = $"testuser-{Guid.NewGuid():N}";
		var email = $"testuser{Guid.NewGuid()}@example.com";
		var password = "TestPassword123!";
		var confirmPassword = "DifferentPassword123!";

		await RegisterAsync(username, email, password, confirmPassword);

		await Expect(Page.GetByText("The password and confirmation password do not match."))
			.ToBeVisibleAsync();
	}
}
