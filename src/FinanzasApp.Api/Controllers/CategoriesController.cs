using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinanzasApp.Core.Entities;
using FinanzasApp.Infrastructure.Data;

namespace FinanzasApp.Api.Controllers;

/// <summary>
/// Controlador REST para gestión de categorías de transacciones.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CategoriesController : ControllerBase
{
    private readonly FinanzasAppDbContext _context;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(
        FinanzasAppDbContext context,
        ILogger<CategoriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todas las categorías activas.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
    {
        var categories = await _context.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return Ok(categories);
    }

    /// <summary>
    /// Obtiene una categoría específica por ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Category>> GetCategory(Guid id)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);

        if (category == null)
        {
            return NotFound(new { message = "Categoría no encontrada" });
        }

        return Ok(category);
    }

    /// <summary>
    /// Crea una nueva categoría.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Category>> CreateCategory(Category category)
    {
        try
        {
            // Validar nombre único
            var exists = await _context.Categories.AnyAsync(c => c.Name == category.Name && c.IsActive);
            if (exists)
            {
                return BadRequest(new { message = "Ya existe una categoría con ese nombre" });
            }

            if (category.Id == Guid.Empty)
            {
                category.Id = Guid.NewGuid();
            }

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría creada: {CategoryId} - {CategoryName}", category.Id, category.Name);

            return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, category);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear categoría");
            return BadRequest(new { message = "Error al crear la categoría", error = ex.Message });
        }
    }

    /// <summary>
    /// Actualiza una categoría existente.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCategory(Guid id, Category category)
    {
        if (id != category.Id)
        {
            return BadRequest(new { message = "El ID no coincide" });
        }

        var existingCategory = await _context.Categories.FindAsync(id);
        if (existingCategory == null || !existingCategory.IsActive)
        {
            return NotFound(new { message = "Categoría no encontrada" });
        }

        try
        {
            existingCategory.Name = category.Name;
            existingCategory.Description = category.Description;
            existingCategory.Color = category.Color;
            existingCategory.Icon = category.Icon;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría actualizada: {CategoryId}", id);

            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await CategoryExists(id))
            {
                return NotFound();
            }
            throw;
        }
    }

    /// <summary>
    /// Elimina lógicamente una categoría (soft delete).
    /// No permite eliminar si tiene transacciones asociadas.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null || !category.IsActive)
        {
            return NotFound(new { message = "Categoría no encontrada" });
        }

        // Validar que no tenga transacciones activas
        var hasTransactions = await _context.Transactions
            .AnyAsync(t => t.CategoryId == id && t.IsActive);

        if (hasTransactions)
        {
            return BadRequest(new { message = "No se puede eliminar una categoría con transacciones asociadas" });
        }

        category.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Categoría eliminada (soft delete): {CategoryId}", id);

        return NoContent();
    }

    private async Task<bool> CategoryExists(Guid id)
    {
        return await _context.Categories.AnyAsync(c => c.Id == id && c.IsActive);
    }
}
