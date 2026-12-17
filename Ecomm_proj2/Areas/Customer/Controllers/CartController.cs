using Ecomm_proj2.DataAccess.Repository.IRepository;
using Ecomm_proj2.Models;
using Ecomm_proj2.Models.Models;
using Ecomm_proj2.Utility;
using Ecomm_proj2.Utility.Payment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using System.Security.Claims;
using System.Text.Json;

namespace Ecomm_proj2.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class CartController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly PayPalPayment _payPalPayment;
        private readonly RazorpayPayment _razorpayPayment;

        public CartController(
            IUnitOfWork unitOfWork,
            PayPalPayment payPalPayment,
            RazorpayPayment razorpayPayment)
        {
            _unitOfWork = unitOfWork;
            _payPalPayment = payPalPayment;
            _razorpayPayment = razorpayPayment;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePayPalOrderAction(
            List<int> selectedIds,
            ShoppingCartVM shoppingCartVM,
            string addressType)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null || selectedIds == null || selectedIds.Count == 0)
                return BadRequest(new { message = "Your cart is empty." });

            selectedIds = selectedIds.Distinct().ToList();

            var cartItems = _unitOfWork.ShoppingCart.GetAll(
                sc => sc.ApplicationUserId == claims.Value &&
                      selectedIds.Contains(sc.Id),
                includeProperties: "Product").ToList();

            if (!cartItems.Any() || cartItems.Count != selectedIds.Count)
                return BadRequest(new { message = "The selected cart items are invalid." });

            var user = _unitOfWork.ApplicationUser.FirstOrDefault(
                au => au.Id == claims.Value);

            if (user == null)
                return NotFound(new { message = "Customer account was not found." });

            var submittedHeader = shoppingCartVM?.OrderHeader ?? new OrderHeader();

            if (addressType == "saved")
            {
                submittedHeader.Name = user.Name;
                submittedHeader.PhoneNumber = user.PhoneNumber;
                submittedHeader.StreetAddress = user.StreetAddress;
                submittedHeader.City = user.City;
                submittedHeader.State = user.State;
                submittedHeader.PostalCode = user.PostalCode;
            }
            else if (addressType == "new")
            {
                if (string.IsNullOrWhiteSpace(submittedHeader.Name) ||
                    string.IsNullOrWhiteSpace(submittedHeader.PhoneNumber) ||
                    string.IsNullOrWhiteSpace(submittedHeader.StreetAddress) ||
                    string.IsNullOrWhiteSpace(submittedHeader.City) ||
                    string.IsNullOrWhiteSpace(submittedHeader.State) ||
                    string.IsNullOrWhiteSpace(submittedHeader.PostalCode))
                {
                    return BadRequest(new { message = "Please complete all delivery address fields." });
                }
            }
            else
            {
                return BadRequest(new { message = "Please select a delivery address." });
            }

            var orderHeader = new OrderHeader
            {
                ApplicationUserId = claims.Value,
                Name = submittedHeader.Name,
                PhoneNumber = submittedHeader.PhoneNumber,
                StreetAddress = submittedHeader.StreetAddress,
                City = submittedHeader.City,
                State = submittedHeader.State,
                PostalCode = submittedHeader.PostalCode,
                OrderStatus = SD.OrderStatusPending,
                PaymentStatus = SD.PaymentStatusPending,
                OrderDate = DateTime.Now,
                OrderTotal = 0
            };

            _unitOfWork.OrderHeader.Add(orderHeader);
            _unitOfWork.Save();

            foreach (var item in cartItems)
            {
                item.Price = SD.GetPriceBasedOnQuantity(
                    item.Count, item.Product.Price,
                    item.Product.Price50, item.Product.Price100);

                orderHeader.OrderTotal += item.Price * item.Count;

                _unitOfWork.OrderDetail.Add(new OrderDetail
                {
                    OrderHeaderId = orderHeader.Id,
                    ProductId = item.ProductId,
                    Price = item.Price,
                    Count = item.Count
                });
            }

            _unitOfWork.Save();

            var paypalOrderId = await _payPalPayment.CreateOrder(
                orderHeader.Id, orderHeader.OrderTotal);

            return Json(new { id = paypalOrderId, orderId = orderHeader.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapturePayPalOrderAction(
            string paypalOrderId, int orderId)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null || string.IsNullOrWhiteSpace(paypalOrderId))
                return Unauthorized(new { message = "Unable to verify the customer." });

            var orderHeader = _unitOfWork.OrderHeader.Get(orderId);
            if (orderHeader == null || orderHeader.ApplicationUserId != claims.Value)
                return NotFound(new { message = "Order was not found." });

            if (orderHeader.PaymentStatus == SD.PaymentStatusApproved)
                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action(
                    nameof(OrderConfirmation), new { id = orderId })
                });

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                od => od.OrderHeaderId == orderId).ToList();

            if (!orderDetails.Any())
                return BadRequest(new { message = "Order details were not found." });

            var paypalOrderResponse = await _payPalPayment.GetOrderDetails(paypalOrderId);
            using var paypalOrderDocument = JsonDocument.Parse(paypalOrderResponse);
            var paypalOrder = paypalOrderDocument.RootElement;

            var purchaseUnits = paypalOrder.GetProperty("purchase_units");
            if (purchaseUnits.GetArrayLength() != 1)
                return BadRequest(new { message = "Unexpected PayPal order details." });

            var purchaseUnit = purchaseUnits[0];
            var customId = purchaseUnit.TryGetProperty("custom_id", out var customIdElement)
                ? customIdElement.GetString()
                : null;
            var paypalAmount = purchaseUnit.GetProperty("amount");
            var currency = paypalAmount.GetProperty("currency_code").GetString();
            var amountText = paypalAmount.GetProperty("value").GetString();

            if (customId != orderId.ToString() || currency != "USD" ||
                !decimal.TryParse(amountText,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var paypalAmountValue) ||
                paypalAmountValue != Convert.ToDecimal(orderHeader.OrderTotal))
            {
                return BadRequest(new { message = "PayPal order does not match this order." });
            }

            var paypalStatus = paypalOrder.GetProperty("status").GetString();
            string captureResponse;

            if (paypalStatus == "APPROVED")
            {
                captureResponse = await _payPalPayment.CaptureOrder(paypalOrderId);
            }
            else if (paypalStatus == "COMPLETED")
            {
                // If the browser retries after a successful capture, reuse the
                // completed PayPal response instead of attempting a second capture.
                captureResponse = paypalOrderResponse;
            }
            else
            {
                return BadRequest(new { message = "PayPal has not approved this order." });
            }

            using var captureDocument = JsonDocument.Parse(captureResponse);
            var captureRoot = captureDocument.RootElement;

            if (captureRoot.GetProperty("status").GetString() != "COMPLETED")
                return BadRequest(new { message = "PayPal payment was not completed." });

            var captures = captureRoot.GetProperty("purchase_units")[0]
                .GetProperty("payments").GetProperty("captures");

            if (captures.GetArrayLength() == 0)
                return BadRequest(new { message = "PayPal did not return a capture transaction." });

            var capture = captures[0];
            var captureAmount = capture.GetProperty("amount");
            var captureCurrency = captureAmount.GetProperty("currency_code").GetString();
            var captureAmountText = captureAmount.GetProperty("value").GetString();

            if (capture.GetProperty("status").GetString() != "COMPLETED" ||
                captureCurrency != "USD" ||
                !decimal.TryParse(captureAmountText,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var capturedAmount) ||
                capturedAmount != Convert.ToDecimal(orderHeader.OrderTotal))
            {
                return BadRequest(new { message = "Captured payment does not match this order." });
            }

            orderHeader.TransactionId = capture.GetProperty("id").GetString();
            orderHeader.PaymentStatus = SD.PaymentStatusApproved;
            orderHeader.OrderStatus = SD.OrderStatusApproved;
            orderHeader.PaymentDate = DateTime.Now;

            var purchasedProductIds = orderDetails
                .Select(od => od.ProductId).Distinct().ToList();
            var purchasedCartItems = _unitOfWork.ShoppingCart.GetAll(
    sc => sc.ApplicationUserId == claims.Value &&
          purchasedProductIds.Contains(sc.ProductId)).ToList();

            if (purchasedCartItems.Any())
                _unitOfWork.ShoppingCart.RemoveRanges(purchasedCartItems);

            _unitOfWork.Save();

            var remainingCount = _unitOfWork.ShoppingCart.GetAll(
                sc => sc.ApplicationUserId == claims.Value).Count();
            HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, remainingCount);

            return Json(new
            {
                success = true,
                redirectUrl = Url.Action(nameof(OrderConfirmation), new { id = orderId })
            });
        }


        // Creates the local order and the corresponding Razorpay order.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRazorpayOrderAction(
            List<int> selectedIds,
            ShoppingCartVM shoppingCartVM,
            string addressType)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null || selectedIds == null || selectedIds.Count == 0)
                return BadRequest(new { message = "Your cart is empty." });

            selectedIds = selectedIds.Distinct().ToList();

            var cartItems = _unitOfWork.ShoppingCart.GetAll(
                sc => sc.ApplicationUserId == claims.Value &&
                      selectedIds.Contains(sc.Id),
                includeProperties: "Product").ToList();

            if (!cartItems.Any() || cartItems.Count != selectedIds.Count)
                return BadRequest(new { message = "The selected cart items are invalid." });

            var user = _unitOfWork.ApplicationUser.FirstOrDefault(
                au => au.Id == claims.Value);

            if (user == null)
                return NotFound(new { message = "Customer account was not found." });

            var submittedHeader = shoppingCartVM?.OrderHeader ?? new OrderHeader();

            if (addressType == "saved")
            {
                submittedHeader.Name = user.Name;
                submittedHeader.PhoneNumber = user.PhoneNumber;
                submittedHeader.StreetAddress = user.StreetAddress;
                submittedHeader.City = user.City;
                submittedHeader.State = user.State;
                submittedHeader.PostalCode = user.PostalCode;
            }
            else if (addressType == "new")
            {
                if (string.IsNullOrWhiteSpace(submittedHeader.Name) ||
                    string.IsNullOrWhiteSpace(submittedHeader.PhoneNumber) ||
                    string.IsNullOrWhiteSpace(submittedHeader.StreetAddress) ||
                    string.IsNullOrWhiteSpace(submittedHeader.City) ||
                    string.IsNullOrWhiteSpace(submittedHeader.State) ||
                    string.IsNullOrWhiteSpace(submittedHeader.PostalCode))
                {
                    return BadRequest(new { message = "Please complete all delivery address fields." });
                }
            }
            else
            {
                return BadRequest(new { message = "Please select a delivery address." });
            }

            var orderHeader = new OrderHeader
            {
                ApplicationUserId = claims.Value,
                Name = submittedHeader.Name,
                PhoneNumber = submittedHeader.PhoneNumber,
                StreetAddress = submittedHeader.StreetAddress,
                City = submittedHeader.City,
                State = submittedHeader.State,
                PostalCode = submittedHeader.PostalCode,
                OrderStatus = SD.OrderStatusPending,
                PaymentStatus = SD.PaymentStatusPending,
                OrderDate = DateTime.Now,
                OrderTotal = 0
            };

            _unitOfWork.OrderHeader.Add(orderHeader);
            _unitOfWork.Save();

            foreach (var item in cartItems)
            {
                item.Price = SD.GetPriceBasedOnQuantity(
                    item.Count, item.Product.Price,
                    item.Product.Price50, item.Product.Price100);

                orderHeader.OrderTotal += item.Price * item.Count;

                _unitOfWork.OrderDetail.Add(new OrderDetail
                {
                    OrderHeaderId = orderHeader.Id,
                    ProductId = item.ProductId,
                    Price = item.Price,
                    Count = item.Count
                });
            }

            _unitOfWork.Save();

            try
            {
                var razorpayOrderId = await _razorpayPayment.CreateOrder(
                    orderHeader.Id, orderHeader.OrderTotal);

                // Temporarily store Razorpay's order ID. After verification,
                // TransactionId will be replaced with the Razorpay payment ID.
                orderHeader.TransactionId = razorpayOrderId;
                _unitOfWork.Save();

                var amountInPaise = decimal.ToInt64(
                    decimal.Round(Convert.ToDecimal(orderHeader.OrderTotal), 2) * 100);

                return Json(new
                {
                    keyId = _razorpayPayment.KeyId,
                    razorpayOrderId,
                    localOrderId = orderHeader.Id,
                    amount = amountInPaise,
                    currency = "INR",
                    name = user.Name,
                    email = user.Email,
                    contact = user.PhoneNumber
                });
            }
            catch (Exception)
            {
                return StatusCode(502, new
                {
                    message = "Razorpay could not create the payment order. Please try again."
                });
            }
        }

        // Verifies the Checkout signature and confirms the payment status with Razorpay.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyRazorpayPayment(
            int orderId,
            string razorpay_order_id,
            string razorpay_payment_id,
            string razorpay_signature)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null)
                return Unauthorized(new { message = "Unable to verify the customer." });

            var orderHeader = _unitOfWork.OrderHeader.Get(orderId);

            if (orderHeader == null ||
                orderHeader.ApplicationUserId != claims.Value)
                return NotFound(new { message = "Order was not found." });

            // Support a retry after a successful verification.
            if (orderHeader.PaymentStatus == SD.PaymentStatusApproved &&
                orderHeader.TransactionId == razorpay_payment_id)
            {
                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action(
                        nameof(OrderConfirmation), new { id = orderId })
                });
            }

            // Compare the Checkout order ID with the ID saved by our server.
            if (string.IsNullOrWhiteSpace(orderHeader.TransactionId) ||
                orderHeader.TransactionId != razorpay_order_id)
                return BadRequest(new { message = "Razorpay order does not match this order." });

            if (!_razorpayPayment.VerifySignature(
                razorpay_order_id, razorpay_payment_id, razorpay_signature))
                return BadRequest(new { message = "Razorpay payment signature is invalid." });

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                od => od.OrderHeaderId == orderId).ToList();

            if (!orderDetails.Any())
                return BadRequest(new { message = "Order details were not found." });

            try
            {
                var paymentResponse = await _razorpayPayment.GetPaymentDetails(
                    razorpay_payment_id);

                using var paymentDocument = JsonDocument.Parse(paymentResponse);
                var payment = paymentDocument.RootElement;

                var paymentStatus = payment.GetProperty("status").GetString();
                var paymentOrderId = payment.GetProperty("order_id").GetString();
                var paymentCurrency = payment.GetProperty("currency").GetString();
                var paymentAmount = payment.GetProperty("amount").GetInt64();

                var expectedAmountInPaise = decimal.ToInt64(
                    decimal.Round(Convert.ToDecimal(orderHeader.OrderTotal), 2) * 100);

                if (paymentStatus != "captured" ||
                    paymentOrderId != razorpay_order_id ||
                    paymentCurrency != "INR" ||
                    paymentAmount != expectedAmountInPaise)
                {
                    return BadRequest(new
                    {
                        message = "Razorpay payment is not captured or does not match this order."
                    });
                }

                orderHeader.TransactionId = razorpay_payment_id;
                orderHeader.PaymentStatus = SD.PaymentStatusApproved;
                orderHeader.OrderStatus = SD.OrderStatusApproved;
                orderHeader.PaymentDate = DateTime.Now;

                var purchasedProductIds = orderDetails
                    .Select(od => od.ProductId).Distinct().ToList();

                var purchasedCartItems = _unitOfWork.ShoppingCart.GetAll(
                    sc => sc.ApplicationUserId == claims.Value &&
                          purchasedProductIds.Contains(sc.ProductId)).ToList();

                if (purchasedCartItems.Any())
                    _unitOfWork.ShoppingCart.RemoveRanges(purchasedCartItems);
                _unitOfWork.Save();

                var remainingCount = _unitOfWork.ShoppingCart.GetAll(
                    sc => sc.ApplicationUserId == claims.Value).Count();

                HttpContext.Session.SetInt32(
                    SD.Ss_CartSessionCount, remainingCount);

                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action(
                        nameof(OrderConfirmation), new { id = orderId })
                });
            }
            catch (Exception)
            {
                return StatusCode(502, new
                {
                    message = "Unable to confirm the Razorpay payment status. Please contact support before retrying."
                });
            }
        }

        [BindProperty]
        public ShoppingCartVM ShoppingCartVM { get; set; }
        public IActionResult Index()
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims == null)
            {
                ShoppingCartVM = new ShoppingCartVM()
                {
                    ListCart = new List<ShoppingCart>()
                };
                return View(ShoppingCartVM);
            }

            // session count
            var count = _unitOfWork.ShoppingCart.GetAll(sc =>
            sc.ApplicationUserId == claims.Value).ToList().Count;
            HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, count);
            ShoppingCartVM = new ShoppingCartVM()
            //****

            {
                ListCart = _unitOfWork.ShoppingCart.GetAll
                (sc => sc.ApplicationUserId == claims.Value, includeProperties: "Product"),
                OrderHeader = new OrderHeader()
            };
            ShoppingCartVM.OrderHeader.OrderTotal = 0;
            ShoppingCartVM.OrderHeader.ApplicationUser = _unitOfWork.
                ApplicationUser.FirstOrDefault(au => au.Id == claims.Value);

            foreach (var list in ShoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceBasedOnQuantity(list.Count,
                    list.Product.Price, list.Product.Price50,
                    list.Product.Price100);
                ShoppingCartVM.OrderHeader.OrderTotal += (list.Price * list.Count);
                if (list.Product.Description.Length > 100)
                {
                    list.Product.Description = list.Product.Description.Substring(0, 99) + "...";
                }
            }

            return View(ShoppingCartVM);
        }
        public IActionResult plus(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);
            cart.Count += 1;
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));
        }

        public IActionResult minus(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);
            if (cart.Count == 1)
                cart.Count = 1;
            else
                cart.Count -= 1;
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));
        }
        public IActionResult delete(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);
            _unitOfWork.ShoppingCart.Remove(cart);
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));
        }
        public IActionResult summary(List<int> selectedIds)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims == null) return NotFound();

            if (selectedIds == null || selectedIds.Count == 0)
            {
                return RedirectToAction(nameof(Index));
            }

            ShoppingCartVM = new ShoppingCartVM()
            {
                ListCart = _unitOfWork.ShoppingCart.GetAll(
                sc => sc.ApplicationUserId == claims.Value
                && selectedIds.Contains(sc.Id),
                includeProperties: "Product"),
                OrderHeader = new OrderHeader()
            };

            if (!ShoppingCartVM.ListCart.Any())
                return RedirectToAction(nameof(Index));

            ShoppingCartVM.OrderHeader.ApplicationUser = _unitOfWork.
                ApplicationUser.FirstOrDefault(au => au.Id == claims.Value);

            foreach (var list in ShoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceBasedOnQuantity(list.Count,
                    list.Product.Price, list.Product.Price50,
                    list.Product.Price100);
                ShoppingCartVM.OrderHeader.OrderTotal += (list.Price * list.Count);
                if (list.Product.Description.Length > 100)
                {
                    list.Product.Description = list.Product.Description.Substring(0, 99) + "...";
                }
            }
            ShoppingCartVM.OrderHeader.Name = ShoppingCartVM.OrderHeader.ApplicationUser.Name;
            ShoppingCartVM.OrderHeader.StreetAddress = ShoppingCartVM.OrderHeader.ApplicationUser.StreetAddress;
            ShoppingCartVM.OrderHeader.City = ShoppingCartVM.OrderHeader.ApplicationUser.City;
            ShoppingCartVM.OrderHeader.State = ShoppingCartVM.OrderHeader.ApplicationUser.State;
            ShoppingCartVM.OrderHeader.PostalCode = ShoppingCartVM.OrderHeader.ApplicationUser.PostalCode;
            ShoppingCartVM.OrderHeader.PhoneNumber = ShoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber;
            return View(ShoppingCartVM);
        }




        [HttpPost]
        [ActionName("summary")]
        [ValidateAntiForgeryToken]
        public IActionResult summaryPost(
            string stripeToken,
            List<int> selectedIds,
            ShoppingCartVM shoppingCartVM,
            string addressType)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null)
                return NotFound();

            // Validate selected products
            if (selectedIds == null || selectedIds.Count == 0)
                return RedirectToAction(nameof(Index));

            selectedIds = selectedIds.Distinct().ToList();

            // Preserve submitted customer details
            ShoppingCartVM = shoppingCartVM;

            if (ShoppingCartVM == null)
                return RedirectToAction(nameof(Index));

            if (ShoppingCartVM.OrderHeader == null)
                ShoppingCartVM.OrderHeader = new OrderHeader();

            // Retrieve only selected products belonging to logged-in user
            ShoppingCartVM.ListCart = _unitOfWork.ShoppingCart.GetAll(
                sc => sc.ApplicationUserId == claims.Value
                && selectedIds.Contains(sc.Id),
                includeProperties: "Product").ToList();

            // Validate retrieved products
            if (!ShoppingCartVM.ListCart.Any() ||
                ShoppingCartVM.ListCart.Count() != selectedIds.Count)
            {
                return RedirectToAction(nameof(Index));
            }

            // Get application user
            ShoppingCartVM.OrderHeader.ApplicationUser =
                _unitOfWork.ApplicationUser.FirstOrDefault(
                    au => au.Id == claims.Value);

            if (ShoppingCartVM.OrderHeader.ApplicationUser == null)
                return NotFound();

            // Handle selected delivery address
            if (addressType == "saved")
            {
                // Use customer's saved profile address
                var user = ShoppingCartVM.OrderHeader.ApplicationUser;

                ShoppingCartVM.OrderHeader.Name = user.Name;
                ShoppingCartVM.OrderHeader.PhoneNumber = user.PhoneNumber;
                ShoppingCartVM.OrderHeader.StreetAddress = user.StreetAddress;
                ShoppingCartVM.OrderHeader.City = user.City;
                ShoppingCartVM.OrderHeader.State = user.State;
                ShoppingCartVM.OrderHeader.PostalCode = user.PostalCode;
            }
            else if (addressType == "new")
            {
                // Validate new delivery address
                if (string.IsNullOrWhiteSpace(ShoppingCartVM.OrderHeader.Name) ||
                    string.IsNullOrWhiteSpace(ShoppingCartVM.OrderHeader.PhoneNumber) ||
                    string.IsNullOrWhiteSpace(ShoppingCartVM.OrderHeader.StreetAddress) ||
                    string.IsNullOrWhiteSpace(ShoppingCartVM.OrderHeader.City) ||
                    string.IsNullOrWhiteSpace(ShoppingCartVM.OrderHeader.State) ||
                    string.IsNullOrWhiteSpace(ShoppingCartVM.OrderHeader.PostalCode))
                {
                    TempData["Error"] = "Please complete all new address fields.";
                    return RedirectToAction(nameof(summary), new { selectedIds });
                }
            }
            else
            {
                return RedirectToAction(nameof(Index));
            }

            ShoppingCartVM.OrderHeader.ApplicationUserId = claims.Value;
            ShoppingCartVM.OrderHeader.OrderTotal = 0;

            // Set order information
            ShoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusPending;
            ShoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusPending;
            ShoppingCartVM.OrderHeader.OrderDate = DateTime.Now;

            _unitOfWork.OrderHeader.Add(ShoppingCartVM.OrderHeader);
            _unitOfWork.Save();

            // Create order details for selected products only
            foreach (var list in ShoppingCartVM.ListCart)
            {
            }

            _unitOfWork.Save();

            // PayPal is processed by the JavaScript SDK endpoints.
            // This form submission remains for Stripe and the existing delayed-payment option.
            if (string.IsNullOrEmpty(stripeToken))
            {
                // Preserve the existing delayed-payment behaviour when no Stripe token is supplied.
                ShoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusDelayPayment;
                ShoppingCartVM.OrderHeader.PaymentDueDate = DateTime.Now.AddDays(30);
                ShoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusApproved;
            }
            else
            {
                // Stripe Checkout supplies stripeToken; keep the existing Stripe payment flow.
                var paymentMethodOptions = new PaymentMethodCreateOptions
                {
                    Type = "card",
                    Card = new PaymentMethodCardOptions
                    {
                        Token = stripeToken
                    }
                };

                var paymentMethodService = new PaymentMethodService();
                var stripePaymentMethod =
                    paymentMethodService.Create(paymentMethodOptions);

                var paymentIntentOptions = new PaymentIntentCreateOptions
                {
                    Amount = Convert.ToInt64(
                        Math.Round(ShoppingCartVM.OrderHeader.OrderTotal * 100)),
                    Currency = "usd",
                    Description = "Order.Id: " +
                        ShoppingCartVM.OrderHeader.Id.ToString(),
                    PaymentMethod = stripePaymentMethod.Id,
                    Confirm = true,
                    ReturnUrl = "https://localhost"
                };

                var paymentIntentService = new PaymentIntentService();

                PaymentIntent intent =
                    paymentIntentService.Create(paymentIntentOptions);

                if (intent.Status.ToLower() == "succeeded")
                {
                    ShoppingCartVM.OrderHeader.TransactionId = intent.Id;
                    ShoppingCartVM.OrderHeader.OrderStatus =
                        SD.OrderStatusApproved;
                    ShoppingCartVM.OrderHeader.PaymentStatus =
                        SD.PaymentStatusApproved;
                    ShoppingCartVM.OrderHeader.PaymentDate = DateTime.Now;
                }
                else
                {
                    ShoppingCartVM.OrderHeader.PaymentStatus =
                        SD.PaymentStatusRejected;
                }
            }

            // Remove selected products only after successful or delayed payment
            if (ShoppingCartVM.OrderHeader.PaymentStatus == SD.PaymentStatusApproved ||
                ShoppingCartVM.OrderHeader.PaymentStatus == SD.PaymentStatusDelayPayment)
            {
                _unitOfWork.ShoppingCart.RemoveRanges(ShoppingCartVM.ListCart);
                _unitOfWork.Save();

                // Update remaining cart count
                var remainingCount = _unitOfWork.ShoppingCart.GetAll(
                    sc => sc.ApplicationUserId == claims.Value).Count();

                HttpContext.Session.SetInt32(
                    SD.Ss_CartSessionCount, remainingCount);
            }

            // Save final payment and order status
            _unitOfWork.Save();

            return RedirectToAction("OrderConfirmation", "Cart",
                new { id = ShoppingCartVM.OrderHeader.Id });
        }


        public IActionResult OrderConfirmation(int id)
        {
            return View(id);
        }
    }
}