using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
namespace WadHasabo.RealEstate.Controllers;
public class HomeController(AppDbContext db):Controller{public async Task<IActionResult> Index(){ViewBag.Total=await db.Properties.CountAsync();ViewBag.Sold=await db.Properties.CountAsync(x=>x.Status==Models.PropertyState.Sold);return View(await db.Properties.Include(x=>x.Images).OrderByDescending(x=>x.IsFeatured).ThenByDescending(x=>x.CreatedAt).Take(9).ToListAsync());}public IActionResult Error()=>View();}
