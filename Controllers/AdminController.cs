using OnlineFoodDeliveryApp.Data;
using OnlineFoodDeliveryApp.Models;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace OnlineFoodDeliveryApp.Controllers
{
    [Authorize] // 🔥 Handles login automatically
    public class AdminController : Controller
    {
        private readonly FoodDbContext db;

        public AdminController()
        {
            db = new FoodDbContext();
        }

        public AdminController(FoodDbContext context)
        {
            db = context;
        }

        // 🔥 Centralized Admin Role Check
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string email = User.Identity.Name;
            var user = db.Users.FirstOrDefault(x => x.Email == email);

            if (user == null || user.RoleId != 1)
            {
                filterContext.Result = RedirectToAction("Login", "Account");
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        // ================= DASHBOARD =================
        public ActionResult AdminDashboard()
        {
            ViewBag.Users = db.Users.Count(x => x.RoleId == 3);
            ViewBag.Owners = db.Users.Count(x => x.RoleId == 2);
            ViewBag.Restaurants = db.Restaurants.Count();
            ViewBag.Foods = db.Foods.Count();
            ViewBag.Orders = db.Orders.Count();
            ViewBag.Revenue = db.Orders.Sum(o => (decimal?)o.TotalAmount) ?? 0;

            return View();
        }
        // ================= VIEW ALL ORDERS =================
        public virtual IQueryable<Order> GetOrdersQuery()
        {
            return db.Orders
                .Include("User")
                .Include("Restaurant");
        }

        public ActionResult ViewOrders()
        {
            var orders = GetOrdersQuery()
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }
        public JsonResult GetAdminLive()
        {
            return Json(new
            {
                users = db.Users.Count(x => x.RoleId == 3),
                owners = db.Users.Count(x => x.RoleId == 2),
                restaurants = db.Restaurants.Count(),
                foods = db.Foods.Count(),
                orders = db.Orders.Count(),

                revenue = db.Orders.Sum(o => (decimal?)o.TotalAmount) ?? 0
            }, JsonRequestBehavior.AllowGet);
        }

        // ================= ANALYTICS =================
        // ================= ANALYTICS =================
        public ActionResult Analytics()
        {
            // Total Revenue
            ViewBag.Revenue = db.Orders.Sum(o => (decimal?)o.TotalAmount) ?? 0;

            // 🔥 Monthly Revenue Data (Last 6 Months)
            var sixMonthsAgo = DateTime.Now.AddMonths(-5);

            var monthlyData = db.Orders
                .Where(o => o.OrderDate >= sixMonthsAgo)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
  .Select(g => new
  {
      g.Key.Month,
      g.Key.Year,
      Revenue = g.Sum(x => x.TotalAmount)
  })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToList();

            ViewBag.ChartLabels = string.Join(",",
                monthlyData.Select(m => $"'{new DateTime(m.Year, m.Month, 1):MMM yyyy}'"));


            ViewBag.ChartData = string.Join(",",
                monthlyData.Select(m => m.Revenue));

            // 🔥 Top Food
            var topFood = db.OrderItems
                .GroupBy(x => x.FoodId)
                .Select(g => new { FoodId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Qty)
                .FirstOrDefault();

            ViewBag.TopFood = topFood != null
                ? db.Foods.Find(topFood.FoodId)?.FoodName
                : "No orders";

            // 🔥 Top Restaurant
            var topRest = db.Orders
                .GroupBy(x => x.RestaurantId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .FirstOrDefault();

            ViewBag.TopRestaurant = topRest != null
                ? db.Restaurants.Find(topRest.Id)?.RestaurantName
                : "No orders";

            return View();
        }


        // ================= ADD OWNER =================
        public ActionResult AddOwner()
        {
            return View();
        }

        [HttpPost]
        public ActionResult AddOwner(User u)
        {
            if (!ModelState.IsValid)
                return View(u);

            u.RoleId = 2;
            u.IsActive = true;

            db.Users.Add(u);
            db.SaveChanges();

            ViewBag.Msg = "Owner Added Successfully";
            ModelState.Clear();

            return View();
        }

        // ================= ADD RESTAURANT =================
        public ActionResult AddRestaurant()
        {
            ViewBag.OwnerList = new SelectList(
                db.Users.Where(x => x.RoleId == 2),
                "UserId", "Name");

            return View();
        }

        [HttpPost]
        public ActionResult AddRestaurant(Restaurant r)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.OwnerList = new SelectList(db.Users.Where(x => x.RoleId == 2), "UserId", "Name");
                return View(r);
            }

            r.IsActive = true;

            db.Restaurants.Add(r);
            db.SaveChanges();

            ViewBag.Msg = "Restaurant Added Successfully";
            ModelState.Clear();

            ViewBag.OwnerList = new SelectList(db.Users.Where(x => x.RoleId == 2), "UserId", "Name");

            return View();
        }

        // ================= ADD CATEGORY =================
        public ActionResult AddCategory()
        {
            return View();
        }

        [HttpPost]
        public ActionResult AddCategory(FoodCategory c)
        {
            if (!ModelState.IsValid)
                return View(c);

            db.FoodCategories.Add(c);
            db.SaveChanges();

            ViewBag.Msg = "Category Added";
            ModelState.Clear();

            return View();
        }

        // ================= ADD FOOD =================
        public ActionResult AddFood()
        {
            ViewBag.Restaurants = new SelectList(db.Restaurants, "RestaurantId", "RestaurantName");
            ViewBag.Categories = new SelectList(db.FoodCategories, "CategoryId", "CategoryName");
            return View();
        }

        [HttpPost]
        public ActionResult AddFood(Food f, HttpPostedFileBase file)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Restaurants = new SelectList(db.Restaurants, "RestaurantId", "RestaurantName");
                ViewBag.Categories = new SelectList(db.FoodCategories, "CategoryId", "CategoryName");
                return View(f);
            }

            f.IsAvailable = true;

            if (file != null && file.ContentLength > 0)
            {
                string path = "/FoodImages/" + Guid.NewGuid() +
                              System.IO.Path.GetExtension(file.FileName);
                file.SaveAs(Server.MapPath(path));
                f.ImageUrl = path;
            }

            db.Foods.Add(f);
            db.SaveChanges();

            ViewBag.Msg = "Food Added Successfully";
            ModelState.Clear();

            ViewBag.Restaurants = new SelectList(db.Restaurants, "RestaurantId", "RestaurantName");
            ViewBag.Categories = new SelectList(db.FoodCategories, "CategoryId", "CategoryName");

            return View();
        }

        // ================= DELETE METHODS =================
        public ActionResult DeleteUser(int id)
        {
            var u = db.Users.Find(id);
            if (u != null)
            {
                db.Users.Remove(u);
                db.SaveChanges();
            }

            return RedirectToAction("ViewUsers");
        }

        // ================= DELETE RESTAURANT =================
        public ActionResult DeleteRestaurant(int id)
        {
            var restaurant = db.Restaurants.Find(id);

            if (restaurant != null)
            {
                // Delete related foods first
                var foods = db.Foods
                    .Where(f => f.RestaurantId == restaurant.RestaurantId)
                    .ToList();

                db.Foods.RemoveRange(foods);

                db.Restaurants.Remove(restaurant);
                db.SaveChanges();
            }

            return RedirectToAction("ViewRestaurants");
        }


        public ActionResult DeleteFood(int id)
        {
            var f = db.Foods.Find(id);
            if (f != null)
            {
                db.Foods.Remove(f);
                db.SaveChanges();
            }

            return RedirectToAction("ViewFoods");
        }
        // ================= VIEW ALL USERS =================
        public ActionResult ViewUsers()
        {
            var users = db.Users
                .OrderByDescending(u => u.UserId)
                .ToList();

            return View(users);
        }
        // ================= VIEW ALL FOODS =================
        public ActionResult ViewFoods()
        {
            var foods = db.Foods
                .Include("Restaurant")   // 🔥 IMPORTANT
                .OrderByDescending(f => f.FoodId)
                .ToList();

            return View(foods);
        }
        // ================= VIEW ALL RESTAURANTS =================
        public ActionResult ViewRestaurants()
        {
            var restaurants = db.Restaurants
                .Include("Owner") // 🔥 load owner also
                .OrderByDescending(r => r.RestaurantId)
                .ToList();

            return View(restaurants);
        }


    }
}
