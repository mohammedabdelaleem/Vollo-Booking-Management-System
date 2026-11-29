
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickify.Utilities.Extensions;

namespace Tickify.Mvc.Areas.Admin.Controllers;

[Area(DefaultRoles.Admin)]
[Authorize(Roles = DefaultRoles.Admin)]

public class UserController(
	UserManager<ApplicationUser> userManager,
	RoleManager<ApplicationRole> roleManager,
	IFileService fileService,
	IUnitOfWork unitOfWork) : Controller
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

		// An admin must not remove their own Admin role by accident. #LEARN-18
		if (user.Id == User.GetUserId() && string.Equals(request.RoleName, DefaultRoles.Admin, StringComparison.OrdinalIgnoreCase))
		{
			TempData["error"] = "You can't change your own Admin role.";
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

		// The list hides your own account, but a request can still send your id. #LEARN-18
		if (user.Id == User.GetUserId())
		{
			TempData["error"] = "You can't lock your own account.";
			return RedirectToAction(nameof(Index));
		}

		var locking = false;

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
			locking = true;
			TempData["success"] = "User locked successfully";
		}

		await _userManager.UpdateAsync(user);

		// Lockout only blocks NEW sign-ins. A new security stamp also ends the sessions that
		// are already open, at their next check (every 30 minutes by default). #LEARN-18
		if (locking)
			await _userManager.UpdateSecurityStampAsync(user);

		return RedirectToAction(nameof(Index));
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken = default)
	{
		var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
		if (user == null)
			return Json(new { success = false, message = "User not found." });

		if (user.Id == User.GetUserId())
			return Json(new { success = false, message = "You can't delete your own account." });

		// Bookings are business records, and they point to their user. #LEARN-18
		if (await unitOfWork.Booking.IsExistsAsync(x => x.UserId == id, cancellationToken))
			return Json(new { success = false, message = "This user has bookings. Lock the account instead." });

		IdentityResult result;
		try
		{
			result = await _userManager.DeleteAsync(user);
		}
		catch (DbUpdateException)
		{
			return Json(new { success = false, message = "This user is in use. Lock the account instead." });
		}

		if (result.Succeeded)
		{
			// The photo goes only after the account is really deleted. #LEARN-18
			_fileService.DeleteImage("Users", user.ImageName);
			return Json(new { success = true, message = "User deleted successfully." });
		}

		return Json(new { success = false, message = "Error while deleting the User." });
	}

}



