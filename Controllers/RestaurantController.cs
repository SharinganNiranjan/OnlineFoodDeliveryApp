using OnlineFoodDeliveryApp.Data;
using OnlineFoodDeliveryApp.Models;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace OnlineFoodDeliveryApp.Controllers
{
    [Authorize]
    public class RestaurantController : Controller
    {
        private readonly FoodDbContext db;

        public RestaurantController()
        {
            db = new FoodDbContext();
        }

        public RestaurantController(FoodDbContext context)
        {
            db = context;
        }


        // ================= DASHBOARD =================
        public ActionResult Dashboard()
        {
            string email = User.Identity.Name;

            var owner = db.Users.FirstOrDefault(x => x.Email == email);
            if (owner == null)
                return RedirectToAction("Login", "Account");

            var restaurant = db.Restaurants.FirstOrDefault(r => r.OwnerId == owner.UserId);
            if (restaurant == null)
                return RedirectToAction("Login", "Account");

            int totalFoods = db.Foods.Count(f => f.RestaurantId == restaurant.RestaurantId);
            int totalOrders = db.Orders.Count(o => o.RestaurantId == restaurant.RestaurantId);

            decimal revenue = db.Orders
                .Where(o => o.RestaurantId == restaurant.RestaurantId && o.Status == "Delivered")
                .Sum(o => (decimal?)o.TotalAmount) ?? 0;

            int delivered = db.Orders
                .Count(o => o.RestaurantId == restaurant.RestaurantId && o.Status == "Delivered");

            int pending = db.Orders
                .Count(o => o.RestaurantId == restaurant.RestaurantId && o.Status != "Delivered");

            var weekly = db.Orders
                .Where(o => o.RestaurantId == restaurant.RestaurantId)
                .ToList()
                .GroupBy(o => o.OrderDate.DayOfWeek)
                .Select(g => new { Day = g.Key.ToString(), Count = g.Count() })
                .ToList();

            ViewBag.RestaurantName = restaurant.RestaurantName;
            ViewBag.TotalFoods = totalFoods;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.Revenue = revenue;
            ViewBag.Delivered = delivered;
            ViewBag.Pending = pending;
            ViewBag.Weekly = weekly;

            return View();
        }


        // ================= ADD FOOD PAGE =================
        public ActionResult AddFood()
        {
            try
            {
                if (!User.Identity.IsAuthenticated)
                    return RedirectToAction("Login", "Account");

                ViewBag.Categories = new SelectList(db.FoodCategories, "CategoryId", "CategoryName");
                return View();
            }
            catch (Exception)
            {
                TempData["Error"] = "Error loading page";
                return RedirectToAction("Dashboard");
            }
        }

        // ================= ADD FOOD POST =================
        [HttpPost]
        public ActionResult AddFood(Food f, HttpPostedFileBase file)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    ViewBag.Categories = new SelectList(db.FoodCategories, "CategoryId", "CategoryName");
                    return View(f);
                }

                string email = User.Identity.Name;

                var owner = db.Users.FirstOrDefault(x => x.Email == email);
                var restaurant = db.Restaurants.FirstOrDefault(r => r.OwnerId == owner.UserId);

                if (restaurant == null)
                    return RedirectToAction("Dashboard");

                f.RestaurantId = restaurant.RestaurantId;
                f.IsAvailable = true;

                if (file != null && file.ContentLength > 0)
                {
                    string path = "/FoodImages/" + Guid.NewGuid() + System.IO.Path.GetExtension(file.FileName);
                    file.SaveAs(Server.MapPath(path));
                    f.ImageUrl = path;
                }

                db.Foods.Add(f);
                db.SaveChanges();

                ViewBag.Msg = "Food Added Successfully 🔥";
                ViewBag.Categories = new SelectList(db.FoodCategories, "CategoryId", "CategoryName");
                return View();
            }
            catch (Exception)
            {
                TempData["Error"] = "Food add failed";
                return RedirectToAction("Dashboard");
            }
        }

        // ================= MY FOODS =================
        public ActionResult MyFoods()
        {
            try
            {
                string email = User.Identity.Name;
                var owner = db.Users.FirstOrDefault(x => x.Email == email);
                var restaurant = db.Restaurants.FirstOrDefault(r => r.OwnerId == owner.UserId);

                if (restaurant == null)
                    return RedirectToAction("Dashboard");

                var foods = db.Foods.Where(f => f.RestaurantId == restaurant.RestaurantId).ToList();
                return View(foods);
            }
            catch (Exception)
            {
                TempData["Error"] = "Error loading foods";
                return RedirectToAction("Dashboard");
            }
        }

        // ================= DELETE FOOD =================
        public ActionResult DeleteFood(int id)
        {
            try
            {
                var food = db.Foods.Find(id);
                if (food != null)
                {
                    db.Foods.Remove(food);
                    db.SaveChanges();
                }
                return RedirectToAction("MyFoods");
            }
            catch (Exception)
            {
                TempData["Error"] = "Delete failed";
                return RedirectToAction("MyFoods");
            }
        }

        // ================= EDIT FOOD PAGE =================
        public ActionResult EditFood(int id)
        {
            try
            {
                var food = db.Foods.Find(id);
                if (food == null)
                    return RedirectToAction("MyFoods");

                ViewBag.Categories = new SelectList(db.FoodCategories,
                    "CategoryId", "CategoryName", food.CategoryId);

                return View(food);
            }
            catch (Exception)
            {
                TempData["Error"] = "Edit load failed";
                return RedirectToAction("MyFoods");
            }
        }

        // ================= EDIT FOOD POST =================
        [HttpPost]
        public ActionResult EditFood(Food f, HttpPostedFileBase file)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    ViewBag.Categories = new SelectList(db.FoodCategories,
                        "CategoryId", "CategoryName", f.CategoryId);
                    return View(f);
                }

                var food = db.Foods.Find(f.FoodId);
                if (food == null)
                    return RedirectToAction("MyFoods");

                food.FoodName = f.FoodName;
                food.Description = f.Description;
                food.Price = f.Price;
                food.CategoryId = f.CategoryId;
                food.IsVeg = f.IsVeg;
                food.IsAvailable = f.IsAvailable;

                if (file != null && file.ContentLength > 0)
                {
                    string path = "/FoodImages/" + Guid.NewGuid() + System.IO.Path.GetExtension(file.FileName);
                    file.SaveAs(Server.MapPath(path));
                    food.ImageUrl = path;
                }

                db.SaveChanges();
                return RedirectToAction("MyFoods");
            }
            catch (Exception)
            {
                TempData["Error"] = "Edit failed";
                return RedirectToAction("MyFoods");
            }
        }

        // ================= MY ORDERS =================
        public ActionResult MyOrders()
        {
            try
            {
                string email = User.Identity.Name;
                var owner = db.Users.FirstOrDefault(x => x.Email == email);
                var restaurant = db.Restaurants.FirstOrDefault(r => r.OwnerId == owner.UserId);

                if (restaurant == null)
                    return RedirectToAction("Dashboard");

                var orders = db.Orders
                    .Include("User")
                    .Include("OrderItems.Food")   // 🔥 LOAD FOOD ITEMS
                    .Where(o => o.RestaurantId == restaurant.RestaurantId)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();

                return View(orders);
            }
            catch (Exception)
            {
                TempData["Error"] = "Error loading orders";
                return RedirectToAction("Dashboard");
            }
        }

        // ================= ORDER STATUS =================
        public ActionResult AcceptOrder(int id)
        {
            try
            {
                var order = db.Orders.Find(id);
                if (order != null)
                {
                    order.Status = "Accepted";
                    db.SaveChanges();
                }
                return RedirectToAction("MyOrders");
            }
            catch (Exception)
            {
                TempData["Error"] = "Action failed";
                return RedirectToAction("MyOrders");
            }
        }

        public ActionResult RejectOrder(int id)
        {
            try
            {
                var order = db.Orders.Find(id);
                if (order != null)
                {
                    order.Status = "Rejected";
                    db.SaveChanges();
                }
                return RedirectToAction("MyOrders");
            }
            catch (Exception)
            {
                TempData["Error"] = "Action failed";
                return RedirectToAction("MyOrders");
            }
        }

        public ActionResult DeliverOrder(int id)
        {
            try
            {
                var order = db.Orders.Find(id);
                if (order != null)
                {
                    order.Status = "Delivered";
                    db.SaveChanges();
                }
                return RedirectToAction("MyOrders");
            }
            catch (Exception)
            {
                TempData["Error"] = "Delivery update failed";
                return RedirectToAction("MyOrders");
            }
        }

        // ================= LIVE JSON =================
        public JsonResult GetDashboardLive()
        {
            try
            {
                string email = User.Identity.Name;
                var owner = db.Users.FirstOrDefault(x => x.Email == email);
                var restaurant = db.Restaurants.FirstOrDefault(r => r.OwnerId == owner.UserId);

                if (restaurant == null)
                    return Json(new { foods = 0, orders = 0, revenue = 0 }, JsonRequestBehavior.AllowGet);

                int foods = db.Foods.Count(f => f.RestaurantId == restaurant.RestaurantId);
                int orders = db.Orders.Count(o => o.RestaurantId == restaurant.RestaurantId);

                decimal revenue = db.Orders
                    .Where(o => o.RestaurantId == restaurant.RestaurantId && o.Status == "Delivered")
                    .Sum(o => (decimal?)o.TotalAmount) ?? 0;

                return Json(new { foods, orders, revenue }, JsonRequestBehavior.AllowGet);
            }
            catch
            {
                return Json(new { foods = 0, orders = 0, revenue = 0 }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}
