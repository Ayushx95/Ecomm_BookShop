using Ecomm_proj2.DataAccess.Repository;
using Ecomm_proj2.DataAccess.Repository.IRepository;
using Ecomm_proj2.Models;
using Ecomm_proj2.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Diagnostics;
using System.Security.Claims;

namespace Ecomm_proj2.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class HomeController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        public HomeController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        //public IActionResult Index()
        //{
        //    var claimsIdentity = (ClaimsIdentity)User.Identity;
        //    var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
        //    if (claims != null)
        //    {
        //        var count = _unitOfWork.ShoppingCart.GetAll(sc =>
        //        sc.ApplicationUserId == claims.Value).ToList().Count;
        //        HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, count);
        //    }

        //    var productList = _unitOfWork.Product.GetAll(includeProperties: "Category,CoverType");
        //    return View(productList);

        //}

        // assignment code
        public IActionResult Index()
        {

            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims != null)
            {
                var count = _unitOfWork.ShoppingCart.GetAll(sc =>
                sc.ApplicationUserId == claims.Value).ToList().Count;
                HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, count);
            }

            var productList = _unitOfWork.Product.GetAll(
                includeProperties: "Category,CoverType").ToList();

            var orderDetails = _unitOfWork.OrderDetail.GetAll();

            var soldCount = orderDetails
                .GroupBy(od => od.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    SoldCount = g.Sum(od => od.Count)
                });

            var sortedProducts = from product in productList
                                 join sold in soldCount
                                 on product.Id equals sold.ProductId into productSold
                                 from sold in productSold.DefaultIfEmpty()
                                 orderby (sold == null ? 0 : sold.SoldCount) descending
                                 select product;

            return View(sortedProducts.ToList());
        }

        // assignment code
        [HttpGet]
        public IActionResult GetAll()
        {
            var productList = _unitOfWork.Product.GetAll();

            var orderDetails = _unitOfWork.OrderDetail.GetAll();

            var soldCount = orderDetails
                .GroupBy(od => od.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    SoldCount = g.Sum(od => od.Count)
                });

            var result = from product in productList
                         join sold in soldCount
                         on product.Id equals sold.ProductId into productSold
                         from sold in productSold.DefaultIfEmpty()
                         select new
                         {
                             product.Id,
                             product.Title,
                             product.Author,
                             product.ListPrice,
                             SoldCount = sold == null ? 0 : sold.SoldCount,
                             product.Price
                         };

            return Json(new { data = result });
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult Details(int id)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims != null)
            {
                var count = _unitOfWork.ShoppingCart.GetAll(sc => sc.ApplicationUserId == claims.Value).ToList().Count;
                HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, count);
            }
            var productInDb = _unitOfWork.Product.FirstOrDefault(p => p.Id == id, includeProperties: "Category,CoverType");
            if (productInDb == null) return NotFound();
            var shoppingCart = new ShoppingCart()
            {
                Product = productInDb,
                ProductId = id
            };
            return View(shoppingCart);
        }

        [HttpPost]
        [Authorize]
        public IActionResult Details(ShoppingCart shoppingCart)
        {
            shoppingCart.Id = 0;
            if (ModelState.IsValid)
            {
                var claimsIdentity = (ClaimsIdentity)(User.Identity);
                var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
                if (claims == null) return NotFound();
                shoppingCart.ApplicationUserId = claims.Value;
                var shoppingCartInDb = _unitOfWork.ShoppingCart.FirstOrDefault(sc => sc.ApplicationUserId == claims.Value &&
                sc.ProductId == shoppingCart.ProductId);
                if (shoppingCartInDb == null)
                    _unitOfWork.ShoppingCart.Add(shoppingCart);
                else
                    shoppingCartInDb.Count += shoppingCart.Count;
                _unitOfWork.Save();
                return RedirectToAction("Index");
            }
            else
            {
                var productInDb = _unitOfWork.Product.FirstOrDefault(p => p.Id == shoppingCart.ProductId, includeProperties: "Category,CoverType");
                if (productInDb == null) return NotFound();
                var shoppingCartEdit = new ShoppingCart()
                {
                    Product = productInDb,
                    ProductId = shoppingCart.ProductId
                };
                return View(shoppingCartEdit);
            }
        }
    }
}
