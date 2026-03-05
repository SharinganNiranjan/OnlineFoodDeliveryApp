using OnlineFoodDeliveryApp.Data;
using OnlineFoodDeliveryApp.Models;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;

namespace OnlineFoodDeliveryApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly FoodDbContext db;

        // Default constructor (for real app)
        public AccountController()
        {
            db = new FoodDbContext();
        }

        // Constructor for unit testing (dependency injection)
        public AccountController(FoodDbContext context)
        {
            db = context;
        }

        // ================= LOGIN =================
        [AllowAnonymous]
        public ActionResult Login()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public ActionResult Login(string email, string password)
        {
            var user = db.Users
                .FirstOrDefault(x => x.Email == email && x.Password == password);

            if (user != null)
            {
                SetAuthCookie(user.Email);

                if (user.RoleId == 1)
                {
                    Session["Role"] = "Admin";
                    return RedirectToAction("AdminDashboard", "Admin"); 
                }



                if (user.RoleId == 2)
                {
                    Session["Role"] = "Restaurant";
                    return RedirectToAction("Dashboard", "Restaurant");
                }

                Session["Role"] = "User";
                return RedirectToAction("UserDashboard", "Home");
            }

            ViewBag.Error = "Invalid Email or Password";
            return View();
        }

        // 🔥 Wrapped for unit testing
        protected virtual void SetAuthCookie(string email)
        {
            FormsAuthentication.SetAuthCookie(email, false);
        }

        // ================= REGISTER =================
        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult Register(User model, string otp)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Pass = model.Password;
                return View(model);
            }

            // OTP Verification
            if (Session["RegOTP"] != null && otp != null)
            {
                if (otp == Session["RegOTP"].ToString())
                {
                    try
                    {
                        User user = (User)Session["TempUser"];

                        user.RoleId = 3;
                        user.IsActive = true;

                        db.Users.Add(user);
                        db.SaveChanges();

                        Session.Clear();

                        ViewBag.Success = "Registration successful. Login now";
                        ModelState.Clear();
                        return View();
                    }
                    catch
                    {
                        ViewBag.Error = "Database error occurred";
                        ViewBag.Pass = model.Password;
                        return View(model);
                    }
                }

                ViewBag.Error = "Wrong OTP";
                ViewBag.ShowOTP = true;
                ViewBag.DemoOTP = Session["RegOTP"];
                ViewBag.Pass = model.Password;
                return View(model);
            }

            // Email already exists
            var existing = db.Users.FirstOrDefault(x => x.Email == model.Email);
            if (existing != null)
            {
                ViewBag.Error = "Email already registered";
                ViewBag.Pass = model.Password;
                return View(model);
            }

            // Generate OTP
            string generatedOTP = new Random().Next(100000, 999999).ToString();

            Session["RegOTP"] = generatedOTP;
            Session["TempUser"] = model;

            ViewBag.ShowOTP = true;
            ViewBag.DemoOTP = generatedOTP;
            ViewBag.Msg = "OTP generated";
            ViewBag.Pass = model.Password;

            return View(model);
        }

        // ================= FORGOT PASSWORD =================
        [AllowAnonymous]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult ForgotPassword(string Email, string otp, string newPassword, string confirmPassword)
        {
            ViewBag.Email = Email;

            if (Session["FP_OTP"] != null && otp != null)
            {
                if (otp != Session["FP_OTP"].ToString())
                {
                    ViewBag.Error = "Wrong OTP";
                    ViewBag.ShowOTP = true;
                    ViewBag.DemoOTP = Session["FP_OTP"];
                    return View();
                }

                if (newPassword != confirmPassword)
                {
                    ViewBag.Error = "Passwords do not match";
                    ViewBag.ShowOTP = true;
                    ViewBag.DemoOTP = Session["FP_OTP"];
                    return View();
                }

                string mail = Session["FP_Email"].ToString();
                var user = db.Users.FirstOrDefault(x => x.Email == mail);

                if (user != null)
                {
                    user.Password = newPassword;
                    db.SaveChanges();
                }

                Session.Clear();
                ViewBag.Msg = "Password changed successfully";
                return View();
            }

            var existing = db.Users.FirstOrDefault(x => x.Email == Email);
            if (existing == null)
            {
                ViewBag.Error = "Email not registered";
                return View();
            }

            string otpGen = new Random().Next(100000, 999999).ToString();

            Session["FP_OTP"] = otpGen;
            Session["FP_Email"] = Email;

            ViewBag.ShowOTP = true;
            ViewBag.DemoOTP = otpGen;
            ViewBag.Msg = "OTP generated";

            return View();
        }

        // ================= LOGOUT =================
        protected virtual void SignOutUser()
        {
            FormsAuthentication.SignOut();
        }

        [AllowAnonymous]
        public ActionResult Logout()
        {
            SignOutUser();
            Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
