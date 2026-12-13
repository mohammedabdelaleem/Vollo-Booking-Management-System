using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vollo.Mvc.Areas.Admin.Controllers;

[Area(DefaultRoles.Admin)]
[Authorize(Roles = DefaultRoles.Admin)]
public class VillaNumberController(IUnitOfWork unitIfWork) : Controller
{
  private readonly IUnitOfWork _unitIfWork = unitIfWork;

  [HttpGet]
  public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
  {
    var villaNumbers = await _unitIfWork.VillaNumber.GetAllAsync(include: q => q.Include(x => x.Villa!), cancellationToken: cancellationToken);
    return View(villaNumbers);
  }

  // BUG - The URL must carry BOTH parts of the key. With only the number, two villas that
  // each have a room "101" made SingleOrDefault throw "more than one element". #LEARN-08
  [HttpGet]
  public async Task<IActionResult> Edit(int? id, int? villaId, CancellationToken cancellationToken = default)
  {

    VillaNumberVM villaNumberVm = new();
    await PopulateVillaListAsync(villaNumberVm, cancellationToken);

    if (id == null)
    {
      villaNumberVm.VillaNumber = new();
      return View(villaNumberVm);
    }

    var villaNumber = await _unitIfWork.VillaNumber.GetAsync(x => x.VillaNo == id && x.VillaId == villaId, include: q => q.Include(x => x.Villa!), cancellationToken: cancellationToken);
    if (villaNumber is null)
      return NotFound();

    villaNumberVm.VillaNumber = villaNumber;
    villaNumberVm.IsEdit = true;
    return View(villaNumberVm);
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Save(
      VillaNumberVM vm,
      CancellationToken cancellationToken = default)
  {
    if (!ModelState.IsValid)
    {
      await PopulateVillaListAsync(vm, cancellationToken);
      return View(nameof(Edit), vm);
    }

    var entity = vm.VillaNumber;

    // BUG - The duplicate check belongs to CREATE only. On edit, the record found the
    // "duplicate" was itself, so saving always failed. #LEARN-08
    var exists = await _unitIfWork.VillaNumber.IsExistsAsync(
        x => x.VillaNo == entity.VillaNo &&
             x.VillaId == entity.VillaId,
        cancellationToken);

    if (!vm.IsEdit && exists)
    {
      ModelState.AddModelError(
          "VillaNumber.VillaNo",
          $"Villa Number {entity.VillaNo} already exists for this villa.");

      await PopulateVillaListAsync(vm, cancellationToken);
      return View(nameof(Edit), vm);
    }

    if (vm.IsEdit && !exists)
      return NotFound();

    //  Determine create/update #LEARN-08
    bool isUpdate = vm.IsEdit;

    await _unitIfWork.VillaNumber.SaveAsyncV2(
        entity,
        isUpdate,
        User?.Identity?.Name ?? "system",
        cancellationToken);

    await _unitIfWork.CompleteAsync(cancellationToken);

    TempData["success"] = isUpdate
        ? "Villa Number updated successfully"
        : "Villa Number created successfully";

    return RedirectToAction(nameof(Index));
  }

  private async Task PopulateVillaListAsync(
      VillaNumberVM vm,
      CancellationToken cancellationToken)
  {
    vm.VillaList = (await _unitIfWork.Villa.GetAllAsync(
                        cancellationToken: cancellationToken))
        .Select(v => new SelectListItem
        {
          Text = v.Name,
          Value = v.Id.ToString()
        });
  }


  [HttpPost]
  [ValidateAntiForgeryToken]
  #region Don't forget
  /* 
* Don't forget
    <form id="deleteForm">
         ====>  @Html.AntiForgeryToken()
    </form>
*/
  #endregion
  // Delete needs the whole composite key too, or it could fail, or hit the wrong villa. #LEARN-08
  public async Task<IActionResult> Delete(int id, int villaId, CancellationToken cancellationToken = default)
  {
    var item = await _unitIfWork.VillaNumber.GetAsync(x => x.VillaNo == id && x.VillaId == villaId, cancellationToken: cancellationToken);
    if (item is null)
      return Json(new { success = false, message = "Villa Number not found." });

    bool successed = _unitIfWork.VillaNumber.Remove(item);
    await _unitIfWork.CompleteAsync(cancellationToken);
    if (successed)
      return Json(new { success = true, message = "Villa Number Deleted Successfully" });

    return Json(new { success = false, message = "Error While Deleting The Villa Number" });


  }
}

