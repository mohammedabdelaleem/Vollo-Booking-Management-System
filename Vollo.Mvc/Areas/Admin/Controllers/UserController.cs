
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickify.Utilities.Extensions;

namespace Tickify.Mvc.Areas.Admin.Controllers;

[Area(DefaultRoles.Admin)]
[Authorize(Roles = DefaultRoles.Admin)]

public class UserController(
	UserManager<ApplicationUser> userManager,
	RoleManager<ApplicationRole> roleManager,
	IFileService fileService) : Controller
{
	private readonly UserManager<ApplicationUser> _userManager = userManager;
	private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
	private readonly IFileService _fileService = fileService;

	public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
	{
		var model = new List<UserRolesVm>();

		// all users without { me [login user] }
		var users = await _userManager.Users.Where(x => x.Id != User.GetUserId()).ToListAsync(cancellationToken);

		foreach (var user in users)
		{
			var userRoles = await _userManager.GetRolesAsync(user);

			model.Add(new UserRolesVm { User = user, UserRoles = (List<string>)userRoles });
		}

		// all roles
		ViewBag.AllRoles = await _roleManager.Roles.ToListAsync(cancellationToken);


		return View(model);
	}


	// SECURITY - A GET request must never change data.
	// Problem: this was a plain link. Another website could redirect a signed-in admin to
	// /Admin/User/UpdateUserRole?UserId=..&RoleName=Admin. The default "SameSite=Lax" cookie
	// is still sent when a link or redirect opens a page, so the role would change.
	// Fix: accept POST only, with the anti-forgery token. #LEARN-05
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> UpdateUserRole(UserRoleRequestVm request, CancellationToken cancellationToken = default)
	{
		var user = string.IsNullOrEmpty(request.UserId) ? null : await _userManager.FindByIdAsync(request.UserId);

		if (user == null || string.IsNullOrEmpty(request.RoleName) || !await _roleManager.RoleExistsAsync(request.RoleName))
		{
			TempData["error"] = "User or role not found.";
			return RedirectToAction(nameof(Index));
		}

		// The button is a toggle: remove the role if the user has it, otherwise add it.
		// Checking first also fixes the old message, which always said "Added". #LEARN-05
		var hasRole = await _userManager.IsInRoleAsync(user, request.RoleName);

		var result = hasRole
			? await _userManager.RemoveFromRoleAsync(user, request.RoleName)
			: await _userManager.AddToRoleAsync(user, request.RoleName);

		if (result.Succeeded)
			TempData["success"] = hasRole ? "User removed from role successfully" : "User added to role successfully";
		else
			TempData["error"] = "The role couldn't be updated.";

		return RedirectToAction(nameof(Index));

	}


	// Locking an account changes data, so it follows the same POST + token rule. #LEARN-05
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> LockUnlock(string id)
	{
		if (string.IsNullOrEmpty(id))
			return View("NotFound");

		var user = await _userManager.FindByIdAsync(id);
		if (user == null)
			return View("NotFound");

		if (user.LockoutEnd != null && user.LockoutEnd > DateTime.UtcNow)
		{
			//  Unlock
			user.LockoutEnd = DateTime.UtcNow;
			TempData["success"] = "User unlocked successfully";
		}
		else
		{
			//  Lock for  
			user.LockoutEnd = DateTime.UtcNow.AddDays(180);
			TempData["success"] = "User locked successfully";
		}

		await _userManager.UpdateAsync(user);
		return RedirectToAction(nameof(Index));
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken = default)
	{
		var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
		if (user == null)
			return Json(new { success = false, message = "User not found." });

		_fileService.DeleteImage("Users", user.ImageName);
		var result = await _userManager.DeleteAsync(user);

		if (result.Succeeded)
			return Json(new { success = true, message = "User deleted successfully." });

		return Json(new { success = false, message = "Error while deleting the User." });
	}

}



