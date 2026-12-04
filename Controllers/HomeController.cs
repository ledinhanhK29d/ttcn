using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

public class HomeController : Controller
{
    private readonly QuanLySanBongService _db;

    public HomeController(QuanLySanBongService db)
    {
        _db = db;
    }

    public IActionResult Index(string? keyword, int? loaiSanId, string? trangThai, decimal? maxPrice)
    {
        var vm = new SanListViewModel
        {
            Keyword = keyword,
            LoaiSanID = loaiSanId,
            TrangThai = trangThai,
            MaxPrice = maxPrice,
            LoaiSans = _db.LoaiSans.ToList(),
            Sans = _db.GetSanCards(keyword, loaiSanId, trangThai, maxPrice),
            TenWebsite = _db.GetConfig("TEN_WEBSITE", "Website sân bóng Demo"),
            GioMoCua = _db.GetConfig("GIO_MO_CUA", "06:00"),
            GioDongCua = _db.GetConfig("GIO_DONG_CUA", "22:00")
        };
        return View(vm);
    }

    public IActionResult PitchDetails(int id)
    {
        var vm = _db.GetSanDetails(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    public IActionResult PricingAndSchedule(DateTime? date, int? loaiSanId)
    {
        var targetDate = date ?? new DateTime(2026, 12, 4);
        var vm = _db.GetPricingAndSchedule(targetDate, loaiSanId);
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
