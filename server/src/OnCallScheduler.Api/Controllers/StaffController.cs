using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnCallScheduler.Api.Data;
using OnCallScheduler.Api.Dtos;
using OnCallScheduler.Api.Models;

namespace OnCallScheduler.Api.Controllers;

[ApiController]
[Route("api/staff")]
public class StaffController : ControllerBase
{
    private readonly SchedulerDbContext _db;

    public StaffController(SchedulerDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<StaffMember>>> GetAll() =>
        await _db.StaffMembers
            .Include(s => s.UnavailableRanges)
            .OrderBy(s => s.Name)
            .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StaffMember>> GetOne(int id)
    {
        var staff = await _db.StaffMembers
            .Include(s => s.UnavailableRanges)
            .FirstOrDefaultAsync(s => s.Id == id);
        return staff is null ? NotFound() : staff;
    }

    [HttpPost]
    public async Task<ActionResult<StaffMember>> Create(StaffUpsertRequest request)
    {
        var staff = new StaffMember
        {
            Name = request.Name.Trim(),
            Role = request.Role?.Trim() ?? string.Empty,
            Color = request.Color ?? "#4f8ef7",
            MaxConsecutiveDays = request.MaxConsecutiveDays ?? 3,
            MinRestDays = request.MinRestDays ?? 1,
        };
        _db.StaffMembers.Add(staff);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id = staff.Id }, staff);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<StaffMember>> Update(int id, StaffUpsertRequest request)
    {
        var staff = await _db.StaffMembers
            .Include(s => s.UnavailableRanges)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (staff is null) return NotFound();

        staff.Name = request.Name.Trim();
        staff.Role = request.Role?.Trim() ?? staff.Role;
        staff.Color = request.Color ?? staff.Color;
        staff.MaxConsecutiveDays = request.MaxConsecutiveDays ?? staff.MaxConsecutiveDays;
        staff.MinRestDays = request.MinRestDays ?? staff.MinRestDays;

        await _db.SaveChangesAsync();
        return staff;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var staff = await _db.StaffMembers.FindAsync(id);
        if (staff is null) return NotFound();

        _db.StaffMembers.Remove(staff);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/unavailability")]
    public async Task<ActionResult<UnavailableRange>> AddUnavailability(int id, UnavailableRangeRequest request)
    {
        if (request.EndDate < request.StartDate)
            return BadRequest(new { error = "endDate must be on or after startDate." });

        var staff = await _db.StaffMembers.FindAsync(id);
        if (staff is null) return NotFound();

        var range = new UnavailableRange
        {
            StaffMemberId = id,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = request.Reason?.Trim(),
        };
        _db.UnavailableRanges.Add(range);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id }, range);
    }

    [HttpDelete("{id:int}/unavailability/{rangeId:int}")]
    public async Task<IActionResult> DeleteUnavailability(int id, int rangeId)
    {
        var range = await _db.UnavailableRanges
            .FirstOrDefaultAsync(r => r.Id == rangeId && r.StaffMemberId == id);
        if (range is null) return NotFound();

        _db.UnavailableRanges.Remove(range);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
