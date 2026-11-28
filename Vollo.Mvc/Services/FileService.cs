namespace Vollo.Mvc.Services;

// IWebHostEnvironment only at this project =====> [wwwrooot]
public class FileService(IWebHostEnvironment webHostEnvironment) : IFileService
{

	public async Task<string> UploadImageAsync(IFormFile image, string savedFolderName,
					string? oldFileName = null, CancellationToken cancellationToken = default)
	{
		// The last line of defence: even if a controller forgets to validate, an invalid
		// file is never written to disk. #LEARN-03
		var extension = await ImageRules.DetectExtensionAsync(image, cancellationToken)
			?? throw new InvalidOperationException(ImageRules.ErrorMessage);

		var uploadedPath = Path.Combine(webHostEnvironment.WebRootPath, "Uploads", savedFolderName);

		// Ensure folder exists
		if (!Directory.Exists(uploadedPath))
			Directory.CreateDirectory(uploadedPath);

		// Generate new file name. The extension comes from the file's content,
		// never from the name the user sent. #LEARN-03
		var fileName = Guid.CreateVersion7().ToString() + extension;
		var path = Path.Combine(uploadedPath, fileName);

		// Save new file
		await using (var stream = File.Create(path))
		{
			await image.CopyToAsync(stream, cancellationToken);
		}

		// Delete the old file only after the new one is safely saved. #LEARN-03
		if (!string.IsNullOrEmpty(oldFileName))
			DeleteImage(savedFolderName, oldFileName);

		return fileName;
	}

	public async Task<List<string>> UploadImagesAsync(
				List<IFormFile> images, string savedFolderName,
				CancellationToken cancellationToken = default)
	{

		var uploadedFileNames = new List<string>();

		foreach (var image in images)
		{
			if (image == null || image.Length == 0)
				continue;

			uploadedFileNames.Add(await UploadImageAsync(image, savedFolderName, cancellationToken: cancellationToken));
		}

		return uploadedFileNames;
	}

	// delete image from server and the full record will remove from db which holds the the item info + image name
	public bool DeleteImage(string savedFolderName, string fileName)
	{
		// SECURITY - "Path traversal": a name like "../../appsettings.json" would point outside
		// the upload folder. Accept a plain file name only. We also never delete "x.png",
		// the placeholder that many records share. #LEARN-03
		if (string.IsNullOrEmpty(fileName) ||
			fileName != Path.GetFileName(fileName) ||
			fileName.Contains('\\') ||
			fileName.Equals("x.png", StringComparison.OrdinalIgnoreCase))
			return false;

		var filePath = Path.Combine(webHostEnvironment.WebRootPath, "Uploads", savedFolderName, fileName);

		if (!File.Exists(filePath))
			return false;

		File.Delete(filePath);
		return true;
	}
}
