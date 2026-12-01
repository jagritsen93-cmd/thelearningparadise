using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheLearningParadise.Data;
using TheLearningParadise.Models;
using TheLearningParadise.Services;
namespace TheLearningParadise.Controllers;
public class AccountController : Controller
{
 private readonly AppDbContext db; private readonly IPasswordService passwords;
 public AccountController(AppDbContext db, IPasswordService passwords){this.db=db;this.passwords=passwords;}
 [HttpGet] public IActionResult Register(){if(User.Identity?.IsAuthenticated==true)return RedirectToAction("Index","Profile");return View();}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Register(string fullName,string username,string email,string password,string confirmPassword)
 {
  if(string.IsNullOrWhiteSpace(fullName)||string.IsNullOrWhiteSpace(username)||string.IsNullOrWhiteSpace(email)||string.IsNullOrWhiteSpace(password)){ModelState.AddModelError("","All fields are required.");}
  if(password!=confirmPassword) ModelState.AddModelError("confirmPassword","Passwords do not match.");
  if(password.Length<8) ModelState.AddModelError("password","Password must contain at least 8 characters.");
  if(await db.Users.AnyAsync(x=>x.Username==username)) ModelState.AddModelError("username","Username is already registered.");
  if(await db.Users.AnyAsync(x=>x.Email==email)) ModelState.AddModelError("email","Email is already registered.");
  if(!ModelState.IsValid)return View();
  db.Users.Add(new User{FullName=fullName.Trim(),Username=username.Trim(),Email=email.Trim().ToLowerInvariant(),PasswordHash=passwords.Hash(password),Role="Student"}); await db.SaveChangesAsync(); TempData["Success"]="Account created. You can now sign in."; return RedirectToAction(nameof(Login));
 }
 [HttpGet] public IActionResult Login(string? returnUrl=null){if(User.Identity?.IsAuthenticated==true)return RedirectToAction("Index","Profile");ViewBag.ReturnUrl=returnUrl;return View();}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Login(string username,string password,string? returnUrl=null)
 {
  var user=await db.Users.SingleOrDefaultAsync(x=>x.Username==username||x.Email==username);
  if(user==null||!user.IsActive||!passwords.Verify(password,user.PasswordHash)){ModelState.AddModelError("","Invalid username/email or password.");return View();}
  var claims=new[]{new Claim(ClaimTypes.NameIdentifier,user.Id.ToString()),new Claim(ClaimTypes.Name,user.FullName),new Claim(ClaimTypes.Role,user.Role),new Claim("Username",user.Username)};
  await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme)));
  if(!string.IsNullOrWhiteSpace(returnUrl)&&Url.IsLocalUrl(returnUrl))return Redirect(returnUrl);
  return user.Role switch {"Admin"=>RedirectToAction("Index","Admin"),"Instructor"=>RedirectToAction("Index","Admin"),_=>RedirectToAction("Index","Student")};
 }
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Logout(){await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);return RedirectToAction("Index","Home");}
 public IActionResult AccessDenied()=>View();
}
