using System.Diagnostics;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Caching.Hybrid;
using Web.Models.Pages;
using WebApplication1.Models;

namespace Web.Service;

public class PagesController : Controller
{
    private readonly ILogger<PagesController> _logger;

    
    public PagesController(
        ILogger<PagesController> logger)
    {
        _logger = logger;
    }

   public IActionResult Main()
    {
        return View();
    }
    public IActionResult BuilderPc()
    {
        return View();
    }
    
    public IActionResult Benchmarks()
    {
        return View();
    }
    
    public IActionResult Trends()
    {
        return View();
    }
    
    public IActionResult AlreadyBuilds()
    {
        return View();
    }
    
    public IActionResult Forum()
    {
        return View();
    }
    public IActionResult Guids()
    {
        return View();
    }
    public IActionResult Products()
    {
        return View();
    }
    
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}