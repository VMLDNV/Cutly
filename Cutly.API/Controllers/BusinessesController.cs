using System.Security.Claims;
using Cutly.API.Data;
using Cutly.API.DTOs.Businesses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using BusinessEntity = Cutly.API.Models.Business.Business;

namespace Cutly.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "BusinessOwner,Admin")]
public class BusinessesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public BusinessesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // POST: api/businesses
    // Създаване на бизнес профил
    [HttpPost]
    [Authorize(Roles = "BusinessOwner")]
    public async Task<ActionResult<BusinessResponse>> Create(
        [FromBody] CreateBusinessRequest request)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        // Проверяваме дали основната категория съществува и е активна.
        var categoryExists = await _context.ServiceCategories
            .AnyAsync(c =>
                c.Id == request.CategoryId &&
                c.IsActive);

        if (!categoryExists)
        {
            return BadRequest(new
            {
                message = "Избраната категория не съществува или е неактивна."
            });
        }

        // Проверяваме подкатегорията, ако е избрана.
        if (request.SubcategoryId.HasValue)
        {
            var subcategoryExists =
                await _context.ServiceSubcategories.AnyAsync(sc =>
                    sc.Id == request.SubcategoryId.Value &&
                    sc.CategoryId == request.CategoryId &&
                    sc.IsActive);

            if (!subcategoryExists)
            {
                return BadRequest(new
                {
                    message = "Избраната подкатегория не принадлежи към категорията или е неактивна."
                });
            }
        }

        var business = new BusinessEntity
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Email = request.Email?.Trim(),
            OwnerId = ownerId,
            CategoryId = request.CategoryId,
            SubcategoryId = request.SubcategoryId,
            IsActive = true
        };

        _context.Businesses.Add(business);

        await _context.SaveChangesAsync();

        var createdBusiness = await _context.Businesses
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Subcategory)
            .FirstAsync(b => b.Id == business.Id);

        var response = MapBusiness(createdBusiness);

        return CreatedAtAction(
            nameof(GetById),
            new { id = business.Id },
            response);
    }

    // GET: api/businesses/my
    // Всички бизнеси на текущия собственик.
    [HttpGet("my")]
    public async Task<ActionResult<List<BusinessResponse>>> GetMyBusinesses()
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var businesses = await _context.Businesses
            .AsNoTracking()
            .Where(b => b.OwnerId == ownerId)
            .Include(b => b.Category)
            .Include(b => b.Subcategory)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return Ok(businesses.Select(MapBusiness).ToList());
    }

    // GET: api/businesses/1
    // Собственикът вижда само собствените си бизнеси.
    // Admin може да преглежда всички.

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BusinessResponse>> GetById(int id)
    {
        IQueryable<BusinessEntity> query = _context.Businesses
            .AsNoTracking()
            .Where(b => b.Id == id);

        if (!User.IsInRole("Admin"))
        {
            var ownerId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(ownerId))
                return Unauthorized();

            query = query.Where(b => b.OwnerId == ownerId);
        }

        var business = await query
            .Include(b => b.Category)
            .Include(b => b.Subcategory)
            .FirstOrDefaultAsync();

        if (business is null)
        {
            return NotFound(new
            {
                message = "Бизнесът не е намерен."
            });
        }

        return Ok(MapBusiness(business));
    }


    private static BusinessResponse MapBusiness(
        BusinessEntity business)
    {
        return new BusinessResponse(
            business.Id,
            business.Name,
            business.Description,
            business.PhoneNumber,
            business.Email,
            business.CategoryId,
            business.Category.Name,
            business.SubcategoryId,
            business.Subcategory?.Name,
            business.CreatedAt,
            business.IsActive);
    }
}
