using Microsoft.Extensions.Options;

namespace Vollo.Mvc.Services;

public class AppOptions
{
	public const string SectionName = "App";

	// The public address of the site, for example https://www.your-domain.com
	public string? BaseUrl { get; set; }

	public static bool IsValidBaseUrl(string? url) =>
		Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}

public interface IAppLinks
{
	string Absolute(HttpRequest request, string path);
}

// SECURITY - "Host header poisoning".
// Problem: links in emails were built from Request.Host. The Host header is sent by the
// client, so an attacker could ask for a password reset for YOUR user while sending
// "Host: evil.com". The user got a real email whose link led to evil.com, carrying the
// secret reset token.
// Fix: build links from an address that WE configure (App:BaseUrl). The request's host is
// used only in Development. #LEARN-10
public class AppLinks(IOptions<AppOptions> options, IWebHostEnvironment environment) : IAppLinks
{
	public string Absolute(HttpRequest request, string path)
	{
		var baseUrl = options.Value.BaseUrl;

		if (string.IsNullOrWhiteSpace(baseUrl))
		{
			if (!environment.IsDevelopment())
				throw new InvalidOperationException("Set App:BaseUrl to the public address of the site.");

			baseUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";
		}
		else if (!string.IsNullOrEmpty(request.PathBase) && path.StartsWith(request.PathBase + "/"))
		{
			// Url.Action already includes the sub-folder, and BaseUrl includes it too.
			path = path[request.PathBase.Value!.Length..];
		}

		return baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
	}
}
