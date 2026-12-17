using Dapper;
using Ecomm_proj2.DataAccess.Repository.IRepository;
using Ecomm_proj2.Models;
using Ecomm_proj2.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecomm_proj2.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
    public class CoverTypeController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        public CoverTypeController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Upsert(int? id)
        {
            CoverType covertype = new CoverType();
            if (id == null) return View(covertype);
            DynamicParameters dynamicParameters = new DynamicParameters();
            dynamicParameters.Add("id", id.Value);
            covertype = _unitOfWork.SP_CALL.OneRecord<CoverType>(SD.SP_GetCoverType, dynamicParameters);
            //covertype = _unitOfWork.CoverType.Get(id.Value);
            if (covertype == null) return NotFound();
            return View(covertype);
        }

        [HttpPost]
        public IActionResult Upsert(CoverType covertype)
        {
            if (covertype == null) return NotFound();
            if (!ModelState.IsValid) return View(covertype);
            DynamicParameters dynamicParameters = new DynamicParameters();
            dynamicParameters.Add("Name", covertype.Name);
            if (covertype.Id == 0)
                //_unitOfWork.CoverType.Add(covertype);
                _unitOfWork.SP_CALL.Execute(SD.SP_CreateCoverTypes, dynamicParameters);
            else
            {
                dynamicParameters.Add("name", covertype.Name);
                _unitOfWork.SP_CALL.Execute(SD.SP_UpdateCoverTypes, dynamicParameters);

            }
                //_unitOfWork.CoverType.Update(covertype);
            //_unitOfWork.Save();
            return RedirectToAction("Index");
        }
        

        #region APIs
        public IActionResult GetAll()
        {
            //var coverTypeList = _unitOfWork.CoverType.GetAll();
            var coverTypeList = _unitOfWork.SP_CALL.List<CoverType>(SD.SP_GetCoverTypes);
            return Json (new {data  = coverTypeList});
        }

        [HttpDelete]
        public IActionResult Delete(int id)
        {
            DynamicParameters dynamicParameters = new DynamicParameters();
            dynamicParameters.Add("id", id);
            var covertypeInDb = _unitOfWork.SP_CALL.OneRecord<CoverType>(SD.SP_GetCoverType, dynamicParameters);
            //var covertypeInDb = _unitOfWork.CoverType.Get(id);
            if (covertypeInDb == null)
                return Json(new
                {
                    success = false,
                    message = "Unable to Delete Data!!!"
                });
            _unitOfWork.SP_CALL.Execute(SD.SP_DeleteCoverTypes, dynamicParameters);  // here there is s in SP_DeleteCoverType mistakely
            //_unitOfWork.CoverType.Remove(covertypeInDb);
            //_unitOfWork.Save();
            return Json(new
            {
                success = true,
                message = "Data Deleted Successfully"
            });

        }
        #endregion
    }
}
