namespace Vollo.Mvc.Services;

// SECURITY - Rules for every uploaded image.
// Problem: files were saved into wwwroot with whatever extension the user sent. Someone could
// upload "evil.html" or "evil.svg", then open it from YOUR domain. Its JavaScript would run
// as your website and could act as any signed-in visitor (stored XSS).
// Fix: check the size, then read the first bytes of the file. Real image formats start with
// a fixed signature, called "magic bytes". The file name and Content-Type are chosen by the
// uploader, so we don't trust them. We also pick the saved extension ourselves.
// Limitation: this proves how the file starts, not that the whole file is a valid image.
// For stronger protection, re-encode images with an image library. #LEARN-03
public static class ImageRules
{
	public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

	public const string ErrorMessage = "Upload a JPG, PNG, GIF or WebP image of 5 MB or less.";

	// Returns the safe extension to save with, or null if the file isn't an accepted image. #LEARN-03
	public static async Task<string?> DetectExtensionAsync(IFormFile file, CancellationToken cancellationToken = default)
	{
		if (file.Length == 0 || file.Length > MaxBytes)
			return null;

		var header = new byte[12];
		await using var stream = file.OpenReadStream();
		var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);

		return read < header.Length ? null : FromHeader(header);
	}

	// SVG is left out on purpose: it is a text format that can contain scripts. #LEARN-03
	private static string? FromHeader(ReadOnlySpan<byte> h)
	{
		if (h.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ".jpg";
		if (h.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
		if (h.StartsWith("GIF87a"u8) || h.StartsWith("GIF89a"u8)) return ".gif";
		if (h.StartsWith("RIFF"u8) && h.Slice(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
		return null;
	}
}
