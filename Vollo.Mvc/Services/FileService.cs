namespace Vollo.Mvc.Services;

// IWebHostEnvironment only at this project =====> [wwwrooot]
public class FileService(IWebHostEnvironment webHostEnvironment) : IFileService
{

	public async Task<string> UploadImageAsync(IFormFile image, string savedFolderName,
					string? oldFileName = null, CancellationToken cancellationToken = default)
	{
		var uploadedPath = Path.Combine(webHostEnvironment.WebRootPath, "Uploads", savedFolderName);

		// Ensure folder exists
		if (!Directory.Exists(uploadedPath))
			Directory.CreateDirectory(uploadedPath);

		// Delete old file if provided
		if (!string.IsNullOrEmpty(oldFileName))
		{
			var oldFilePath = Path.Combine(uploadedPath, oldFileName);
			if (File.Exists(oldFilePath))
				File.Delete(oldFilePath);
		}

		// Generate new file name
		var fileName = Guid.CreateVersion7().ToString() + Path.GetExtension(image.FileName);
		var path = Path.Combine(uploadedPath, fileName);

		// Save new file
		await using var stream = File.Create(path);
		await image.CopyToAsync(stream, cancellationToken);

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
		if (string.IsNullOrEmpty(fileName))
			return false;

		var filePath = Path.Combine(webHostEnvironment.WebRootPath, "Uploads", savedFolderName, fileName);

		if (!File.Exists(filePath))
			return false;

		File.Delete(filePath);
		return true;
	}
}
