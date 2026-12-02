using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

public class HomeController : Controller
{
    private readonly MockDataService _data;

    public HomeController(MockDataService data)
    {
        _data = data;
    }

    public IActionResult Index(string? keyword, int? pitchTypeId, PitchStatus? status, decimal? maxPrice)
    {
        var vm = new PitchListViewModel
        {
            Keyword = keyword,
            PitchTypeId = pitchTypeId,
            Status = status,
            MaxPrice = maxPrice,
            PitchTypes = _data.PitchTypes.ToList(),
            Pitches = _data.GetPitchCards(keyword, pitchTypeId, status, maxPrice),
            Config = _data.Config
        };
        return View(vm);
    }

    public IActionResult PitchDetails(int id)
    {
        var vm = _data.GetPitchDetails(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    public IActionResult PricingAndSchedule(DateTime? date, int? pitchTypeId)
    {
        var targetDate = date ?? DateTime.Today;
        var vm = _data.GetPricingAndSchedule(targetDate, pitchTypeId);
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
