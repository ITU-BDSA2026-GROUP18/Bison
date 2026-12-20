namespace Bison.Playwright.Tests;

using System.Diagnostics;
using Bison.Repository;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Starts Bison.Razor as a real process once for all tests in the "BisonServer" collection,
/// and kills it when they are done.
/// </summary>
public sealed class BisonServerFixture : IAsyncLifetime
{
	public const string BaseUrl = "http://localhost:5299";

	// Program.cs resolves BISONDBPATH as "../Database/<name>" relative to the working directory (src/Bison.Razor)
	private const string DbFileName = "e2e-test.db";

	private const int MaxOutputLines = 30;

	private Process? _server;
	private readonly Queue<string> _outputTail = new();

	private void RecordOutput(string? line)
	{
		if (line is null)
			return;
		lock (_outputTail)
		{
			_outputTail.Enqueue(line);
			if (_outputTail.Count > MaxOutputLines)
				_outputTail.Dequeue();
		}
	}

	private string OutputTail()
	{
		lock (_outputTail)
			return string.Join('\n', _outputTail);
	}

	public string RepoRoot { get; } = FindRepoRoot();

	/// <summary>Absolute path of the SQLite DB the app uses. Open it in E2E tests to assert on stored data.</summary>
	public string DbPath => Path.Combine(RepoRoot, "src", "Database", DbFileName);

	public BisonDbContext CreateDbContext() =>
		new(
			new DbContextOptionsBuilder<BisonDbContext>().UseSqlite($"Data Source={DbPath}").Options
		);

	public async Task InitializeAsync()
	{
		var razorDir = Path.Combine(RepoRoot, "src", "Bison.Razor");

		var startInfo = new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = razorDir,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		// --no-launch-profile: ignore launchSettings.json, we set everything ourselves
		foreach (var arg in new[] { "run", "--no-launch-profile", "--urls", BaseUrl })
			startInfo.ArgumentList.Add(arg);

		// Development => Program.cs deletes, migrates and seeds the DB on startup, so every run starts fresh
		startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
		startInfo.Environment["BISONDBPATH"] = DbFileName;

		_server = Process.Start(startInfo)!;
		// Drain output so the process never blocks on a full pipe, and keep the tail for error messages
		_server.OutputDataReceived += (_, e) => RecordOutput(e.Data);
		_server.ErrorDataReceived += (_, e) => RecordOutput(e.Data);
		_server.BeginOutputReadLine();
		_server.BeginErrorReadLine();

		await WaitUntilReadyAsync(TimeSpan.FromMinutes(2));
	}

	public Task DisposeAsync()
	{
		if (_server is { HasExited: false })
		{
			// dotnet run spawns the app as a child process, so kill the whole tree
			_server.Kill(entireProcessTree: true);
			_server.WaitForExit();
		}
		_server?.Dispose();
		return Task.CompletedTask;
	}

	private async Task WaitUntilReadyAsync(TimeSpan timeout)
	{
		using var http = new HttpClient();
		var deadline = DateTime.UtcNow + timeout;

		while (DateTime.UtcNow < deadline)
		{
			if (_server!.HasExited)
			{
				// Let the async readers deliver the last lines before reporting them
				_server.WaitForExit();
				throw new InvalidOperationException(
					$"Bison.Razor exited early with code {_server.ExitCode}. "
						+ $"Is another Bison.Razor running and locking its build output? Last output:\n{OutputTail()}"
				);
			}

			try
			{
				var response = await http.GetAsync(BaseUrl);
				if (response.IsSuccessStatusCode)
					return;
			}
			catch (HttpRequestException)
			{
				// Not listening yet
			}

			await Task.Delay(500);
		}

		throw new TimeoutException($"Bison.Razor did not respond on {BaseUrl} within {timeout}");
	}

	private static string FindRepoRoot()
	{
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Bison.slnx")))
			dir = dir.Parent;
		return dir?.FullName
			?? throw new DirectoryNotFoundException("Could not find repo root (Bison.slnx)");
	}
}

/// <summary>Put [Collection("BisonServer")] on a test class to share one running server.</summary>
[CollectionDefinition("BisonServer")]
public class BisonServerCollection : ICollectionFixture<BisonServerFixture> { }
