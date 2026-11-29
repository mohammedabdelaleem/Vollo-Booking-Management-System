using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Areas.Admin.Controllers;

[Area(DefaultRoles.Admin)]
[Authorize(Roles = DefaultRoles.Admin)]
public class RoleController(RoleManager<ApplicationRole> roleManager) : Controller
{
	private readonly RoleManager<ApplicationRole> _roleManager = roleManager;

	public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
	{
		var roles = await _roleManager.Roles.ToListAsync(cancellationToken);
		return View(roles);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> SetDefault(string roleId, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrEmpty(roleId))
		{
			TempData["error"] = "Invalid role selected.";
			return RedirectToAction(nameof(Index));
		}

		var roles = await _roleManager.Roles.ToListAsync(cancellationToken);
		var targetRole = roles.FirstOrDefault(r => r.Id == roleId);

		if (targetRole == null)
		{
			TempData["error"] = "Role not found.";
			return RedirectToAction(nameof(Index));
		}

		foreach (var role in roles)
		{
			bool shouldBeDefault = role.Id == roleId;
			if (role.IsDefault != shouldBeDefault)
			{
				role.IsDefault = shouldBeDefault;
				await _roleManager.UpdateAsync(role);
			}
		}

		TempData["success"] = $"'{targetRole.Name}' has been set as the default role!";
		return RedirectToAction(nameof(Index));
	}


	[HttpGet]
	public async Task<IActionResult> Edit(string? id, CancellationToken cancellationToken = default)
	{
		if (id == null)
			return View(new RoleVm());

		var role = await _roleManager.Roles
			.Where(x => x.Id == id)
			.ProjectToType<RoleVm>()
			.SingleOrDefaultAsync(cancellationToken);

		return role is null ? NotFound() : View(role); // #LEARN-18
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Save(RoleVm item, CancellationToken cancellationToken = default)
	{
		if (!ModelState.IsValid)
		{
			return View(nameof(Edit), item);
		}

		if (string.IsNullOrEmpty(item.Id))
		{

			if (await _roleManager.RoleExistsAsync(item.Name))
			{
				ModelState.AddModelError("", "Role already exists.");
				return View(nameof(Edit), item);
			}

			var newRole = new ApplicationRole
			{
				Name = item.Name,
				NormalizedName = item.Name.ToUpperInvariant(),
				IsDefault = item.IsDefault,
				CreatedAt = DateTime.UtcNow,
			};

			// Identity reports failures in the result. Ignoring it showed "success" even
			// when nothing was saved. #LEARN-18
			var created = await _roleManager.CreateAsync(newRole);
			if (!created.Succeeded)
				return ShowRoleErrors(created, item);

			// Ensure only one default role
			if (item.IsDefault)
			{
				await UnsetOtherDefaultsAsync(newRole.Id, cancellationToken);
			}

			TempData["success"] = "Role has been created successfully!";
		}
		else
		{
			// UPDATE
			var targetRole = await _roleManager.Roles
				.FirstOrDefaultAsync(x => x.Id == item.Id, cancellationToken);

			if (targetRole == null)
			{
				TempData["error"] = "Role not found.";
				return RedirectToAction(nameof(Index));
			}

			if (IsBuiltIn(targetRole.Name) && targetRole.Name != item.Name)
			{
				ModelState.AddModelError("", "The built-in Admin and Member roles can't be renamed.");
				return View(nameof(Edit), item);
			}

			targetRole.Name = item.Name;
			targetRole.NormalizedName = item.Name.ToUpperInvariant();


			var updated = await _roleManager.UpdateAsync(targetRole);
			if (!updated.Succeeded)
				return ShowRoleErrors(updated, item);

			if (item.IsDefault)
			{
				await UnsetOtherDefaultsAsync(targetRole.Id, cancellationToken);
			}

			TempData["success"] = "Role has been updated successfully!";
		}

		return RedirectToAction(nameof(Index));
	}

	private IActionResult ShowRoleErrors(IdentityResult result, RoleVm item)
	{
		foreach (var error in result.Errors)
			ModelState.AddModelError("", error.Description);

		return View(nameof(Edit), item);
	}

	// The code depends on these two names: [Authorize(Roles = "Admin")] stops working if the
	// Admin role is renamed or deleted, and nobody could manage the site. #LEARN-18
	private static bool IsBuiltIn(string? roleName) =>
		string.Equals(roleName, DefaultRoles.Admin, StringComparison.OrdinalIgnoreCase) ||
		string.Equals(roleName, DefaultRoles.Member, StringComparison.OrdinalIgnoreCase);

	private async Task UnsetOtherDefaultsAsync(string roleId, CancellationToken cancellationToken)
	{
		var roles = await _roleManager.Roles.ToListAsync(cancellationToken);

		foreach (var role in roles)
		{
			bool shouldBeDefault = role.Id == roleId;
			if (role.IsDefault != shouldBeDefault)
			{
				role.IsDefault = shouldBeDefault;
				await _roleManager.UpdateAsync(role);
			}
		}
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(string id, [FromServices] UserManager<ApplicationUser> userManager,
		CancellationToken cancellationToken = default)
	{
		var role = await _roleManager.Roles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
		if (role == null)
			return Json(new { success = false, message = "Role not found." });

		if (IsBuiltIn(role.Name))
			return Json(new { success = false, message = "The built-in Admin and Member roles can't be deleted." });

		// Deleting a role would also remove it from everyone who has it. #LEARN-18
		if ((await userManager.GetUsersInRoleAsync(role.Name!)).Count > 0)
			return Json(new { success = false, message = "Remove this role from its users first." });

		var result = await _roleManager.DeleteAsync(role);

		if (result.Succeeded)
			return Json(new { success = true, message = "Role deleted successfully." });

		return Json(new { success = false, message = "Error while deleting the role." });
	}
}
