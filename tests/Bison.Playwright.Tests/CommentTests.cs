namespace Bison.Playwright.Tests;

using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

[Collection("BisonServer")]
public class CommentTests : BisonPageTest
{
	private readonly BisonServerFixture _fixture;

	public CommentTests(BisonServerFixture fixture) => _fixture = fixture;

	[Fact]
	public async Task CommentOnAnObservationIsStoredAndVisible()
	{
		await Page.GotoAsync("/obs");
		var (Username, Email, Password) = await RegisterNewUserAsync();

		await Page.GotoAsync("/ob/1");
		var text = $"This is a comment {Guid.NewGuid()}";

		var form = Page.Locator("#comment-form");
		await form.GetByPlaceholder("Write a comment").FillAsync(text);
		await form.GetByRole(AriaRole.Button, new() { Name = "Comment" }).ClickAsync();

		// Ensure the comment appears on the page after submission
		await Expect(Page.Locator("#commentslist").GetByText(text)).ToBeVisibleAsync();

		// Ensure that the comment exists in the database by checking the API endpoint
		await using var db = _fixture.CreateDbContext();
		var comment = await db.Comments.Include(c => c.Author).SingleAsync(c => c.Text == text);

		Assert.Equal(Username, comment.Author.UserName);
		Assert.Equal(1, comment.ObservationId);
		Assert.Null(comment.ParentCommentId);
	}

	[Fact]
	public async Task ReplyToACommentIsStoredAndVisible()
	{
		await Page.GotoAsync("/obs");
		var (Username, Email, Password) = await RegisterNewUserAsync();

		await Page.GotoAsync("/ob/1");
		var commentText = $"This is a comment {Guid.NewGuid()}";

		var commentForm = Page.Locator("#comment-form");
		await commentForm.GetByPlaceholder("Write a comment").FillAsync(commentText);
		await commentForm.GetByRole(AriaRole.Button, new() { Name = "Comment" }).ClickAsync();

		// Ensure the comment appears on the page after submission
		await Expect(Page.Locator("#commentslist").GetByText(commentText)).ToBeVisibleAsync();

		var replyText = $"This is a reply {Guid.NewGuid()}";
		var postedComment = Page.Locator("#commentslist li", new() { HasText = commentText });
		await postedComment.Locator("summary").ClickAsync();
		var replyForm = postedComment.Locator("#comment-form");
		await replyForm.GetByPlaceholder("Write a reply").FillAsync(replyText);
		await replyForm.GetByRole(AriaRole.Button, new() { Name = "Reply" }).ClickAsync();

		// Ensure the reply appears on the page after submission
		await Expect(
				Page.Locator("#commentslist li", new() { HasText = commentText })
					.GetByText(replyText)
			)
			.ToBeVisibleAsync();

		// Ensure that the reply exists in the database by checking the API endpoint
		await using var db = _fixture.CreateDbContext();
		var reply = await db.Comments.Include(c => c.Author).SingleAsync(c => c.Text == replyText);

		Assert.Equal(Username, reply.Author.UserName);
		Assert.Equal(1, reply.ObservationId);
		Assert.NotNull(reply.ParentCommentId);
	}

	[Fact]
	public async Task CommentOnAnObservationRequiresLogin()
	{
		await Page.GotoAsync("/ob/1");
		var text = $"This is a comment {Guid.NewGuid()}";

		var form = Page.Locator("#comment-form");
		await form.GetByPlaceholder("Write a comment").FillAsync(text);
		await form.GetByRole(AriaRole.Button, new() { Name = "Comment" }).ClickAsync();

		// Ensure the user is redirected to the login page
		await Expect(Page)
			.ToHaveURLAsync("/Identity/Account/Login?ReturnUrl=%2Fob%2F1%3Fhandler%3DComment");
	}
}
