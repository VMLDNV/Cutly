using Cutly.API.Data;
using Cutly.API.DTOs.ServiceCategories;
using Cutly.API.Models.Salon;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cutly.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServiceCategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ServiceCategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/servicecategories
    // GET: api/servicecategories?includeInactive=true (Admin only)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ServiceCategoryResponse>>> GetAll(
        [FromQuery] bool includeInactive = false)
    {
        if (includeInactive && !User.IsInRole("Admin"))
            return Forbid();

        var categories = await _context.ServiceCategories
            .AsNoTracking()
            .Where(c => includeInactive || c.IsActive)
            .Include(c => c.Subcategories
                .Where(sc => includeInactive || sc.IsActive))
            .OrderBy(c => c.Name)
            .ToListAsync();

        return Ok(categories.Select(MapCategory));
    }

    // GET: api/servicecategories/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceCategoryResponse>> GetById(
        int id,
        [FromQuery] bool includeInactive = false)
    {
        if (includeInactive && !User.IsInRole("Admin"))
            return Forbid();

        var category = await _context.ServiceCategories
            .AsNoTracking()
            .Where(c => c.Id == id && (includeInactive || c.IsActive))
            .Include(c => c.Subcategories
                .Where(sc => includeInactive || sc.IsActive))
            .FirstOrDefaultAsync();

        if (category is null)
            return NotFound(new { message = "Категорията не е намерена." });

        return Ok(MapCategory(category));
    }

    // POST: api/servicecategories
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ServiceCategoryResponse>> Create(
        [FromBody] CreateServiceCategoryRequest request)
    {
        var name = request.Name.Trim();

        var alreadyExists = await _context.ServiceCategories
            .AnyAsync(c => c.Name.ToLower() == name.ToLower());

        if (alreadyExists)
            return Conflict(new { message = "Категория с това име вече съществува." });

        var category = new ServiceCategory
        {
            Name = name,
            Description = request.Description?.Trim(),
            Icon = request.Icon?.Trim(),
            IsActive = true
        };

        _context.ServiceCategories.Add(category);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = category.Id },
            MapCategory(category));
    }

    // PUT: api/servicecategories/5
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ServiceCategoryResponse>> Update(
        int id,
        [FromBody] UpdateServiceCategoryRequest request)
    {
        var category = await _context.ServiceCategories
            .Include(c => c.Subcategories.Where(sc => sc.IsActive))
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category is null)
            return NotFound(new { message = "Категорията не е намерена." });

        var name = request.Name.Trim();

        var alreadyExists = await _context.ServiceCategories
            .AnyAsync(c =>
                c.Id != id &&
                c.Name.ToLower() == name.ToLower());

        if (alreadyExists)
            return Conflict(new { message = "Категория с това име вече съществува." });

        category.Name = name;
        category.Description = request.Description?.Trim();
        category.Icon = request.Icon?.Trim();

        if (request.IsActive.HasValue)
            category.IsActive = request.IsActive.Value;

        await _context.SaveChangesAsync();

        return Ok(MapCategory(category));
    }

    // DELETE: api/servicecategories/5
    // Soft delete
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var category = await _context.ServiceCategories
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category is null)
            return NotFound(new { message = "Категорията не е намерена." });

        category.IsActive = false;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // POST: api/servicecategories/5/subcategories
    [Authorize(Roles = "Admin")]
    [HttpPost("{categoryId:int}/subcategories")]
    public async Task<ActionResult<ServiceSubcategoryResponse>> CreateSubcategory(
        int categoryId,
        [FromBody] CreateServiceSubcategoryRequest request)
    {
        var category = await _context.ServiceCategories
            .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);

        if (category is null)
            return NotFound(new { message = "Активната категория не е намерена." });

        var name = request.Name.Trim();

        var alreadyExists = await _context.ServiceSubcategories
            .AnyAsync(sc =>
                sc.CategoryId == categoryId &&
                sc.Name.ToLower() == name.ToLower());

        if (alreadyExists)
            return Conflict(new { message = "Тази подкатегория вече съществува." });

        var subcategory = new ServiceSubcategory
        {
            Name = name,
            Description = request.Description?.Trim(),
            CategoryId = categoryId,
            IsActive = true
        };

        _context.ServiceSubcategories.Add(subcategory);
        await _context.SaveChangesAsync();

        return StatusCode(
            StatusCodes.Status201Created,
            MapSubcategory(subcategory));
    }

    // PUT: api/servicecategories/subcategories/5
    [Authorize(Roles = "Admin")]
    [HttpPut("subcategories/{id:int}")]
    public async Task<ActionResult<ServiceSubcategoryResponse>> UpdateSubcategory(
        int id,
        [FromBody] UpdateServiceSubcategoryRequest request)
    {
        var subcategory = await _context.ServiceSubcategories
            .FirstOrDefaultAsync(sc => sc.Id == id);

        if (subcategory is null)
            return NotFound(new { message = "Подкатегорията не е намерена." });

        var name = request.Name.Trim();

        var alreadyExists = await _context.ServiceSubcategories
            .AnyAsync(sc =>
                sc.Id != id &&
                sc.CategoryId == subcategory.CategoryId &&
                sc.Name.ToLower() == name.ToLower());

        if (alreadyExists)
            return Conflict(new { message = "Тази подкатегория вече съществува." });

        subcategory.Name = name;
        subcategory.Description = request.Description?.Trim();

        if (request.IsActive.HasValue)
            subcategory.IsActive = request.IsActive.Value;

        await _context.SaveChangesAsync();

        return Ok(MapSubcategory(subcategory));
    }

    // DELETE: api/servicecategories/subcategories/5
    // Soft delete
    [Authorize(Roles = "Admin")]
    [HttpDelete("subcategories/{id:int}")]
    public async Task<IActionResult> DeactivateSubcategory(int id)
    {
        var subcategory = await _context.ServiceSubcategories
            .FirstOrDefaultAsync(sc => sc.Id == id);

        if (subcategory is null)
            return NotFound(new { message = "Подкатегорията не е намерена." });

        subcategory.IsActive = false;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static ServiceCategoryResponse MapCategory(
        ServiceCategory category)
    {
        return new ServiceCategoryResponse(
            category.Id,
            category.Name,
            category.Description,
            category.Icon,
            category.IsActive,
            category.Subcategories
                .OrderBy(sc => sc.Name)
                .Select(MapSubcategory)
                .ToList());
    }

    private static ServiceSubcategoryResponse MapSubcategory(
        ServiceSubcategory subcategory)
    {
        return new ServiceSubcategoryResponse(
            subcategory.Id,
            subcategory.CategoryId,
            subcategory.Name,
            subcategory.Description,
            subcategory.IsActive);
    }
}