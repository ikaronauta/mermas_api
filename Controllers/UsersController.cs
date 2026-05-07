using Merma_API.Data;
using Merma_API.Models;
using Merma_API.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Merma_API.Controllers;

[ApiController]
[Route("[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Users
    [Authorize]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<User>>>> GetUsers()
    {
        try
        {
            var users = await _context.Users.ToListAsync();

            var response = new ApiResponse<List<User>>
            {
                Status = "OK",
                Data = users,
                Message = "Usuarios consultados con éxito"
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(new ApiResponse<List<User>>
            {
                Status = "FAIL",
                Data = new List<User>(),
                Message = "Error al consultar los usuarios",
                Error = ex.Message
            });
        }
    }

    // GET: /users/5
    [Authorize]
    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new ApiResponse<List<User>>
                {
                    Status = "FAIL",
                    Data = new List<User>(),
                    Message = "Usuario no encontrado",
                    Error = "NOT FOUND"
                });
            }

            var response = new ApiResponse<List<User>>
            {
                Status = "OK",
                Data = new List<User>() { user },
                Message = "Usuarios consultados con éxito"
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(new ApiResponse<List<User>>
            {
                Status = "FAIL",
                Data = new List<User>(),
                Message = "Error al consultar el usuario",
                Error = ex.Message
            });
        }
    }

    // PUT: /Users/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutUser(int id, User user)
    {
        if (id != user.Id)
        {
            return BadRequest();
        }

        _context.Entry(user).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!UserExists(id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
    }

    // POST: api/Users
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<User>> PostUser(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetUser", new { id = user.Id }, user);
    }

    // DELETE: api/Users/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool UserExists(int id)
    {
        return _context.Users.Any(e => e.Id == id);
    }
}
