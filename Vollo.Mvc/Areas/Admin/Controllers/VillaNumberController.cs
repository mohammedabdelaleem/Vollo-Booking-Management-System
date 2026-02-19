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

  [HttpGet]
  public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken = default)
  {

    VillaNumberVM villaNumberVm = new()
    {
      VillaList = (await _unitIfWork.Villa.GetAllAsync(cancellationToken: cancellationToken))
                    .Select(u => new SelectListItem { Text = u.Name, Value = u.Id.ToString() }),
    };

    if (id == null)
    {
      villaNumberVm.VillaNumber = new();
      return View(villaNumberVm);
    }
    else
    {
      var villaNumber = await _unitIfWork.VillaNumber.GetAsync(x => x.VillaNo == id, include: q => q.Include(x => x.Villa!), cancellationToken: cancellationToken);
      villaNumberVm.VillaNumber = villaNumber!;
      return View(villaNumberVm);
    }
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

    //  Check duplicate
    bool isDuplicate = await _unitIfWork.VillaNumber.IsExistsAsync(
        x => x.VillaNo == entity.VillaNo &&
             x.VillaId == entity.VillaId ,
        cancellationToken);

    if (isDuplicate)
    {
      ModelState.AddModelError(
          nameof(entity.VillaNo),
          $"Villa Number {entity.VillaNo} already exists for this villa.");

      await PopulateVillaListAsync(vm, cancellationToken);
      return View(nameof(Edit), vm);
    }

    //  Determine create/update 
    bool isUpdate = entity.Id > 0;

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
  public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
  {
    var item = await _unitIfWork.VillaNumber.GetAsync(x => x.VillaNo == id, cancellationToken: cancellationToken);

    bool successed = _unitIfWork.VillaNumber.Remove(item!);
    await _unitIfWork.CompleteAsync(cancellationToken);
    if (successed)
      return Json(new { success = true, message = "Villa Number Deleted Successfully" });

    return Json(new { success = false, message = "Error While Deleting The Villa Number" });


  }
}

