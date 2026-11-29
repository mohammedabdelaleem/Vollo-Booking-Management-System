using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Vollo.Mvc.Services;

// SECURITY - "Rate limiting".
// Problem: account lockout stops many guesses on ONE account. It doesn't stop one computer
// from trying one common password on thousands of accounts ("password spraying"), or from
// making us send thousands of emails.
// Fix: allow each IP address only a few sign-in, sign-up and reset requests per minute.
// Note: behind a proxy, every visitor can appear to have the proxy's IP address. See the
// deployment notes in README.md. This counter lives in memory, so each server counts
// separately. #LEARN-17
public static class RateLimits
{
	public const string Auth = "auth";
	public const int AuthRequestsPerMinute = 10;

	public static IServiceCollection AddAuthRateLimit(this IServiceCollection services) =>
		services.AddRateLimiter(options =>
		{
			options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

			// Writing a message also stops the "page not found" screen from replacing it.
			options.OnRejected = async (context, cancellationToken) =>
			{
				context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
				await context.HttpContext.Response.WriteAsync(
					"Too many attempts. Please wait a minute, then try again.", cancellationToken);
			};

			options.AddPolicy(Auth, httpContext => RateLimitPartition.GetFixedWindowLimiter(
				httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
				_ => new FixedWindowRateLimiterOptions { PermitLimit = AuthRequestsPerMinute, Window = TimeSpan.FromMinutes(1) }));
		});
}
