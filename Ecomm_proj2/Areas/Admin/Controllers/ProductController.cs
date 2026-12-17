
using Ecomm_proj2.DataAccess.Repository.IRepository;
using Ecomm_proj2.Models;
using Ecomm_proj2.Models.Models.ViewModels;
using Ecomm_proj2.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ecomm_proj2.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
    public class ProductController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductController(
            IUnitOfWork unitOfWork,
            IWebHostEnvironment webHostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
        }

        public IActionResult Index()
        {
            return View();
        }

        // GET: Create or Update Product
        public IActionResult Upsert(int? id)
        {
            ProductVM productVM = new ProductVM()
            {
                Product = new Product()
            };

            PopulateDropdowns(productVM);

            if (id == null || id == 0)
            {
                return View(productVM);
            }

            productVM.Product = _unitOfWork.Product.Get(id.Value);

            if (productVM.Product == null)
            {
                return NotFound();
            }

            return View(productVM);
        }

        // POST: Create or Update Product
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Upsert(ProductVM productVM)
        {
            if (productVM.Product == null)
            {
                return NotFound();
            }

            string? oldImageUrl = null;

            if (productVM.Product.Id != 0)
            {
                var existingProduct = _unitOfWork.Product.Get(
                    productVM.Product.Id);

                if (existingProduct == null)
                {
                    return NotFound();
                }

                oldImageUrl = existingProduct.ImageUrl;
            }

            productVM.Product.ImageUrl = oldImageUrl;

            if (!ModelState.IsValid)
            {
                PopulateDropdowns(productVM);
                return View(productVM);
            }

            var files = HttpContext.Request.Form.Files;
            string? newImagePath = null;

            if (files.Count > 0 && files[0].Length > 0)
            {
                var file = files[0];

                var extension = Path.GetExtension(
                    file.FileName).ToLowerInvariant();

                string[] allowedExtensions =
                {
                    ".jpg", ".jpeg", ".png", ".webp"
                };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "Product.ImageUrl",
                        "Please upload a JPG, PNG or WEBP image.");

                    PopulateDropdowns(productVM);
                    return View(productVM);
                }

                if (file.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "Product.ImageUrl",
                        "Image size must not exceed 5 MB.");

                    PopulateDropdowns(productVM);
                    return View(productVM);
                }

                var fileName = Guid.NewGuid().ToString()
                    + extension;

                // Works on Windows and Linux
                var uploads = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "products");

                // Create folder if it does not exist
                Directory.CreateDirectory(uploads);

                newImagePath = Path.Combine(uploads, fileName);

                using (var fileStream = new FileStream(
                    newImagePath, FileMode.CreateNew))
                {
                    file.CopyTo(fileStream);
                }

                // Browser-compatible URL
                productVM.Product.ImageUrl =
                    "/images/products/" + fileName;
            }

            try
            {
                if (productVM.Product.Id == 0)
                {
                    _unitOfWork.Product.Add(productVM.Product);
                }
                else
                {
                    _unitOfWork.Product.Update(productVM.Product);
                }

                _unitOfWork.Save();
            }
            catch
            {
                // Remove new image if database save fails
                if (newImagePath != null &&
                    System.IO.File.Exists(newImagePath))
                {
                    System.IO.File.Delete(newImagePath);
                }

                throw;
            }

            // Delete previous image after successful save
            if (newImagePath != null)
            {
                DeleteImage(oldImageUrl);
            }

            return RedirectToAction("Index");
        }

        // Populate Category and Cover Type dropdowns
        private void PopulateDropdowns(ProductVM productVM)
        {
            productVM.CategoryList =
                _unitOfWork.Category.GetAll()
                .Select(cl => new SelectListItem()
                {
                    Text = cl.Name,
                    Value = cl.Id.ToString()
                });

            productVM.CoverTypeList =
                _unitOfWork.CoverType.GetAll()
                .Select(ct => new SelectListItem()
                {
                    Text = ct.Name,
                    Value = ct.Id.ToString()
                });
        }

        // Delete product image safely
        private void DeleteImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return;
            }

            var normalizedUrl = imageUrl.Replace('\\', '/');

            if (!normalizedUrl.StartsWith(
                "/images/products/", StringComparison.Ordinal))
            {
                return;
            }

            var fileName = Path.GetFileName(normalizedUrl);

            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName == "." || fileName == "..")
            {
                return;
            }

            var imagePath = Path.Combine(
                _webHostEnvironment.WebRootPath,
                "images",
                "products",
                fileName);

            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
        }

        #region API CALLS

        [HttpGet]
        public IActionResult GetAll()
        {
            return Json(new
            {
                data = _unitOfWork.Product.GetAll()
            });
        }

        [HttpDelete]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var productInDb = _unitOfWork.Product.Get(id);

            if (productInDb == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Unable To Delete Data!!!"
                });
            }

            var imageUrl = productInDb.ImageUrl;

            _unitOfWork.Product.Remove(productInDb);
            _unitOfWork.Save();

            DeleteImage(imageUrl);

            return Json(new
            {
                success = true,
                message = "Data deleted successfully !!!"
            });
        }

        #endregion
    }
}
