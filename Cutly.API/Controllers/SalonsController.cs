using Cutly.API.Data;
using Cutly.API.Models.Salon;
using Cutly.API.Models.Appointments;
using Cutly.API.DTOs.Salons;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Cutly.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalonsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public SalonsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/salons
    // GET: api/salons?categoryId=2
    [HttpGet]
    public async Task<IActionResult> GetSalons(
        [FromQuery] int? categoryId = null)
    {
        // Проверяваме дали категорията съществува и е активна.
        if (categoryId.HasValue)
        {
            var categoryExists = await _context.ServiceCategories
                .AnyAsync(c =>
                    c.Id == categoryId.Value &&
                    c.IsActive);

            if (!categoryExists)
            {
                return NotFound(new
                {
                    message = "Категорията не е намерена или е неактивна."
                });
            }
        }

        var salonsQuery = _context.Salons
            .AsNoTracking();

        // Филтрираме по категорията на бизнеса.
        if (categoryId.HasValue)
        {
            salonsQuery = salonsQuery.Where(salon =>
                salon.Business.IsActive &&
                salon.Business.CategoryId == categoryId.Value);
        }

        var salons = await salonsQuery
            .Select(salon => new
            {
                salon.Id,
                salon.Name,
                salon.Description,
                salon.Address,
                salon.City,
                salon.ImageUrl,

                BusinessCategoryId = salon.Business.CategoryId,
                CategoryName = salon.Business.Category.Name,
                CategoryIcon = salon.Business.Category.Icon,

                SubcategoryName =
                    salon.Business.Subcategory != null &&
                    salon.Business.Subcategory.IsActive
                        ? salon.Business.Subcategory.Name
                        : null,

                // Подкатегорията на бизнеса.
                // Запазваме списъка за съвместимост с Mobile.
                Subcategories = _context.Businesses
                    .Where(b =>
                        b.Id == salon.BusinessId &&
                        b.SubcategoryId != null &&
                        b.Subcategory != null &&
                        b.Subcategory.IsActive)
                    .Select(b => b.Subcategory!.Name)
                    .ToList(),

                AverageRating = _context.Reviews
                    .Where(review =>
                        review.Appointment.SalonEmployee.SalonId == salon.Id &&
                        review.Appointment.Status == AppointmentStatus.Completed)
                    .Select(review => (double?)review.Rating)
                    .Average(),

                ReviewCount = _context.Reviews
                    .Count(review =>
                        review.Appointment.SalonEmployee.SalonId == salon.Id &&
                        review.Appointment.Status == AppointmentStatus.Completed)
            })
            .ToListAsync();

        return Ok(salons);
    }

    // GET: api/salons/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSalonDetails(int id)
    {
        var salon = await _context.Salons
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SalonDetailsDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                City = s.City,
                Address = s.Address,
                PhoneNumber = s.PhoneNumber,
                Email = s.Email,
                ImageUrl = s.ImageUrl,

                AverageRating = _context.Reviews
                    .Where(review =>
                        review.Appointment.SalonEmployee.SalonId == s.Id &&
                        review.Appointment.Status == AppointmentStatus.Completed)
                    .Select(review => (double?)review.Rating)
                    .Average(),

                ReviewCount = _context.Reviews
                    .Count(review =>
                        review.Appointment.SalonEmployee.SalonId == s.Id &&
                        review.Appointment.Status == AppointmentStatus.Completed),

                Employees = _context.SalonEmployees
                    .Where(employee =>
                        employee.SalonId == s.Id &&
                        employee.IsActive)
                    .Select(employee => new SalonEmployeeDto
                    {
                        EmployeeId = employee.EmployeeId,

                        FullName = (
                            employee.Employee.FirstName + " " +
                            employee.Employee.LastName
                        ).Trim(),

                        JobTitle = employee.JobTitle,

                        Services = _context.EmployeeServices
                            .Where(es =>
                                es.SalonEmployeeId == employee.Id &&
                                es.IsActive &&
                                es.Service.IsActive)
                            .Select(es => new EmployeeServiceDto
                            {
                                EmployeeServiceId = es.Id,
                                ServiceId = es.ServiceId,
                                ServiceName = es.Service.Name,
                                Description = es.Service.Description,
                                Price = es.Price,
                                DurationMinutes = es.DurationMinutes
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (salon is null)
        {
            return NotFound(new
            {
                message = "Салонът не беше намерен."
            });
        }

        return Ok(salon);
    }

    // GET: api/salons/business/2
    [Authorize(Roles = "BusinessOwner,Admin")]
    [HttpGet("business/{businessId:int}")]
    public async Task<IActionResult> GetBusinessSalons(int businessId)
    {
        var business = await _context.Businesses
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == businessId);

        if (business is null)
        {
            return NotFound(new
            {
                message = "Бизнесът не беше намерен."
            });
        }

        // Собственикът може да вижда само обектите
        // към собствените си бизнеси.
        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId) ||
                business.OwnerId != userId)
            {
                return Forbid();
            }
        }

        var salons = await _context.Salons
            .AsNoTracking()
            .Where(s => s.BusinessId == businessId)
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.City,
                s.Address,
                s.PhoneNumber,
                s.Email,
                s.ImageUrl,
                s.BusinessId,
                CategoryName = s.Business.Category.Name
            })
            .ToListAsync();

        return Ok(salons);
    }


    // POST: api/salons
    [Authorize(Roles = "BusinessOwner,Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateSalon(
        [FromBody] CreateSalonRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.City))
        {
            return BadRequest(new
            {
                message = "Името на обекта и градът са задължителни."
            });
        }

        var business = await _context.Businesses
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b =>
                b.Id == request.BusinessId &&
                b.IsActive);

        if (business is null)
        {
            return BadRequest(new
            {
                message = "Бизнесът не съществува или е неактивен."
            });
        }

        if (business.Category is null ||
            !business.Category.IsActive)
        {
            return BadRequest(new
            {
                message = "Бизнесът няма активна категория."
            });
        }

        // Проверка на собствеността.
        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId) ||
                business.OwnerId != userId)
            {
                return Forbid();
            }
        }

        var salonName = request.Name.Trim();

        // Проверяваме за съществуващ обект със същото име
        // в рамките на същия бизнес.
        var salonAlreadyExists = await _context.Salons
            .AnyAsync(s =>
                s.BusinessId == business.Id &&
                s.Name.ToLower() == salonName.ToLower());

        if (salonAlreadyExists)
        {
            return Conflict(new
            {
                message = "Вече съществува обект с това име в този бизнес."
            });
        }

        var salon = new Salon
        {
            Name = salonName,
            Description = request.Description?.Trim(),
            City = request.City.Trim(),
            Address = request.Address?.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Email = request.Email?.Trim(),
            BusinessId = business.Id
        };

        _context.Salons.Add(salon);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetSalonDetails),
            new { id = salon.Id },
            new
            {
                salon.Id,
                salon.Name,
                salon.City,
                salon.Address,
                salon.BusinessId,
                CategoryId = business.CategoryId,
                CategoryName = business.Category.Name,
                CategoryIcon = business.Category.Icon
            });
    }

}

public sealed class CreateSalonRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string City { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Email { get; set; }

    public int BusinessId { get; set; }
}
