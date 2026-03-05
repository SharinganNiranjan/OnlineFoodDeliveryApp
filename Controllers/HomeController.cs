using OnlineFoodDeliveryApp.Data;
using OnlineFoodDeliveryApp.Models;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace OnlineFoodDeliveryApp.Controllers
{
    [Authorize]   // 🔥 Only this line handles authentication
    public class HomeController : Controller
    {
        private readonly FoodDbContext db;

        public HomeController()
        {
            db = new FoodDbContext();
        }

        public HomeController(FoodDbContext context)
        {
            db = context;
        }

        // 🔥 Helper method to get logged-in user
        protected virtual User GetCurrentUser()
        {
            string email = User.Identity.Name;
            return db.Users.FirstOrDefault(x => x.Email == email);
        }
        protected virtual IQueryable<Food> GetFoodsQuery()
        {
            return db.Foods.Include("Restaurant");
        }

        // ================= USER DASHBOARD =================
        public ActionResult UserDashboard(string search, string sort)
        {
            var foods = GetFoodsQuery().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                foods = foods.Where(f =>
                    f.FoodName.ToLower().Contains(search) ||
                    f.Restaurant.RestaurantName.ToLower().Contains(search));
            }

            switch (sort)
            {
                case "price_asc":
                    foods = foods.OrderBy(f => f.Price);
                    break;
                case "price_desc":
                    foods = foods.OrderByDescending(f => f.Price);
                    break;
                case "name_asc":
                    foods = foods.OrderBy(f => f.FoodName);
                    break;
                case "name_desc":
                    foods = foods.OrderByDescending(f => f.FoodName);
                    break;
                default:
                    foods = foods.OrderBy(f => f.FoodId);
                    break;
            }
         
            return View(foods.ToList());
        }

        // ================= ADD TO CART =================
        [HttpPost]
        public JsonResult AddToCart(int id)
        {
            var user = GetCurrentUser();

            var existing = db.Carts
                .FirstOrDefault(x => x.FoodId == id && x.UserId == user.UserId);

            if (existing != null)
                existing.Quantity += 1;
            else
            {
                db.Carts.Add(new Cart
                {
                    UserId = user.UserId,
                    FoodId = id,
                    Quantity = 1
                });
            }

            db.SaveChanges();

            int cartCount = db.Carts
                .Where(x => x.UserId == user.UserId)
                .Sum(x => (int?)x.Quantity) ?? 0;

            return Json(new { success = true, count = cartCount });
        }

        // ================= VIEW CART =================
        public ActionResult ViewCart()
        {
            var user = GetCurrentUser();
            var cart = db.Carts.Where(x => x.UserId == user.UserId).ToList();
            return View(cart);
        }

        // ================= UPDATE CART QUANTITY =================
        public ActionResult UpdateQuantity(int id, int change)
        {
            var user = GetCurrentUser();

            var cartItem = db.Carts
                .FirstOrDefault(x => x.CartId == id && x.UserId == user.UserId);

            if (cartItem != null)
            {
                cartItem.Quantity += change;

                if (cartItem.Quantity <= 0)
                    db.Carts.Remove(cartItem);

                db.SaveChanges();
            }

            return RedirectToAction("ViewCart");
        }

        // ================= CHECKOUT =================
        public ActionResult Checkout()
        {
            var user = GetCurrentUser();

            var cartItems = db.Carts.Where(x => x.UserId == user.UserId).ToList();
            if (!cartItems.Any())
                return RedirectToAction("UserDashboard");

            var addresses = db.UserAddresses
                .Where(x => x.UserId == user.UserId)
                .ToList();

            return View(addresses);
        }

        [HttpPost]

        public ActionResult Checkout(int addressId)
        {
            Session["SelectedAddress"] = addressId;
            return RedirectToAction("Payment");
        }

        // ================= PAYMENT =================
        public ActionResult Payment()
        {
            if (Session["SelectedAddress"] == null)
                return RedirectToAction("Checkout");

            return View();
        }
        [HttpPost]
        public ActionResult ProcessPayment(string method)
        {
            var user = GetCurrentUser();

            if (Session["SelectedAddress"] == null)
                return RedirectToAction("Checkout");

            int addressId = Convert.ToInt32(Session["SelectedAddress"]);
            var address = db.UserAddresses.Find(addressId);

            var cartItems = db.Carts
                .Where(x => x.UserId == user.UserId)
                .ToList();

            if (!cartItems.Any())
                return RedirectToAction("UserDashboard");

            // 🔥 GROUP BY RESTAURANT
            var grouped = cartItems
                .GroupBy(x => db.Foods.Find(x.FoodId).RestaurantId);

            foreach (var group in grouped)
            {
                int restId = group.Key;
                decimal total = 0;

                foreach (var item in group)
                {
                    var food = db.Foods.Find(item.FoodId);
                    total += food.Price * item.Quantity;
                }

                // CREATE ORDER FOR THIS RESTAURANT
                Order order = new Order
                {
                    UserId = user.UserId,
                    RestaurantId = restId,
                    AddressId = addressId,
                    DeliveryAddress = address.FullAddress + ", " + address.City,
                    TotalAmount = total,
                    Status = "Order Placed",
                    OrderDate = DateTime.Now
                };

                db.Orders.Add(order);
                db.SaveChanges();

                // ADD ITEMS FOR THIS ORDER
                foreach (var item in group)
                {
                    var food = db.Foods.Find(item.FoodId);

                    db.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        FoodId = item.FoodId,
                        Quantity = item.Quantity,
                        Price = food.Price
                    });
                }

                db.SaveChanges();
            }

            // CLEAR CART
            db.Carts.RemoveRange(cartItems);
            db.SaveChanges();

            Session.Remove("SelectedAddress");

            return RedirectToAction("PaymentSuccess");
        }

        public ActionResult PaymentSuccess()
        {
            return View();
        }

        // ================= ORDERS =================
        public ActionResult MyOrders()
        {
            var user = GetCurrentUser();
            var orders = db.Orders.Where(x => x.UserId == user.UserId).ToList();
            return View(orders);
        }

        // ================= PROFILE =================
        public ActionResult MyProfile()
        {
            var user = GetCurrentUser();

            ViewBag.Addresses = db.UserAddresses
                .Where(x => x.UserId == user.UserId)
                .ToList();

            return View(user);
        }

        [HttpPost]
        public ActionResult MyProfile(User model, HttpPostedFileBase file)
        {
            var user = GetCurrentUser();

            user.Name = model.Name;
            user.Phone = model.Phone;
            user.Password = model.Password;

            if (file != null && file.ContentLength > 0)
            {
                string path = "/UserImages/" + Guid.NewGuid() +
                              System.IO.Path.GetExtension(file.FileName);
                file.SaveAs(Server.MapPath(path));
                user.ImagePath = path;
            }

            db.SaveChanges();

            ViewBag.Msg = "Profile updated!";
            return View(user);
        }

        // ================= ADDRESS =================
        public ActionResult MyAddresses()
        {
            var user = GetCurrentUser();
            var addresses = db.UserAddresses
                .Where(x => x.UserId == user.UserId)
                .ToList();

            return View(addresses);
        }

        public ActionResult AddAddress()
        {
            return View();
        }

        [HttpPost]
   
        public ActionResult AddAddress(UserAddress model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);   // 🚨 THIS IS REQUIRED
            }

            var user = GetCurrentUser();

            if (user == null)
                return RedirectToAction("Login", "Account");

            model.UserId = user.UserId;

            db.UserAddresses.Add(model);
            db.SaveChanges();

            return RedirectToAction("MyAddresses");
        }


        public ActionResult DeleteAddress(int id)
        {
            var addr = db.UserAddresses.Find(id);
            if (addr != null)
            {
                db.UserAddresses.Remove(addr);
                db.SaveChanges();
            }

            return RedirectToAction("MyAddresses");
        }

        // ================= BUY NOW =================
        public ActionResult BuyNow(int id)
        {
            var user = GetCurrentUser();

            var existing = db.Carts
                .FirstOrDefault(x => x.FoodId == id && x.UserId == user.UserId);

            if (existing != null)
                existing.Quantity += 1;
            else
            {
                db.Carts.Add(new Cart
                {
                    UserId = user.UserId,
                    FoodId = id,
                    Quantity = 1
                });
            }

            db.SaveChanges();

            return RedirectToAction("Checkout");
        }

        // ================= LIVE SEARCH =================
        [HttpGet]
        public PartialViewResult LiveSearch(string term, string sort)
        {
            var foods = GetFoodsQuery().AsQueryable();

            if (!string.IsNullOrWhiteSpace(term))
            {
                term = term.ToLower();
                foods = foods.Where(f =>
                    f.FoodName.ToLower().Contains(term) ||
                    f.Restaurant.RestaurantName.ToLower().Contains(term));
            }

            switch (sort)
            {
                case "price_asc":
                    foods = foods.OrderBy(f => f.Price);
                    break;
                case "price_desc":
                    foods = foods.OrderByDescending(f => f.Price);
                    break;
                case "name_asc":
                    foods = foods.OrderBy(f => f.FoodName);
                    break;
                case "name_desc":
                    foods = foods.OrderByDescending(f => f.FoodName);
                    break;
                default:
                    foods = foods.OrderBy(f => f.FoodId);
                    break;
            }

            return PartialView("Foodlistui", foods.ToList());
        }
    }
}
