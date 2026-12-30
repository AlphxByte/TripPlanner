using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ItemsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ItemsController(ApplicationDbContext context)
        {
            _db = context;
        }

        public async Task<IActionResult> Index()
        {
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            var items = await (from item in _db.Items
                               orderby item.Name
                               select item).ToListAsync();
            
            ViewBag.Items = items;
            return View();
        }

        [HttpGet]
        public IActionResult New()
        {
            Item item = new Item();

            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> New(Item item)
        {
            if (!ModelState.IsValid)
            {
                return View(item);
            }

            bool exists = await _db.Items.AnyAsync(i => i.Name.ToLower() == item.Name.Trim().ToLower());

            if (!exists)
            {
                item.Name = item.Name.Trim();
                _db.Items.Add(item);
                await _db.SaveChangesAsync();
                TempData["message"] = "Item successfully created.";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Index");
            }
            else
            {
                ModelState.AddModelError(nameof(item.Name), "Item already exists.");
                return View(item);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Item? item = await _db.Items.FindAsync(id);

            if (item is null)
            {
                return NotFound();
            }

            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Item requestItem)
        {
            Item? it = await _db.Items.FindAsync(id);

            if (it is null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                string trimmed = requestItem.Name.Trim();

                if (await _db.Items.AnyAsync(i => i.Name.ToLower() == trimmed.ToLower() && i.Id != it.Id))
                {
                    ModelState.AddModelError(nameof(it.Name), "Item already exists.");
                    return View(requestItem);
                }

                it.Name = trimmed;
                await _db.SaveChangesAsync();
                TempData["message"] = "Item has been successfully edited.";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Index");
            }
            else
            {
                return View(requestItem);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            Item? item = await _db.Items.FindAsync(id);

            if (item is null)
            {
                return NotFound();
            }

            _db.Items.Remove(item);
            await _db.SaveChangesAsync();
            TempData["message"] = "Item has been successfully deleted.";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }
    }
}
