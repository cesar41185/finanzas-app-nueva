using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinanzasApp.Core.Entities;
using FinanzasApp.Infrastructure.Data;

namespace FinanzasApp.Api.Controllers;

/// <summary>
/// Controlador REST para gestión de transacciones financieras.
/// Soporta operaciones CRUD con conversión multimoneda USD/VES.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TransactionsController : ControllerBase
{
    private readonly FinanzasAppDbContext _context;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(
        FinanzasAppDbContext context,
        ILogger<TransactionsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todas las transacciones activas.
    /// </summary>
    /// <returns>Lista de transacciones con sus categorías</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Transaction>>> GetTransactions()
    {
        var transactions = await _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.IsActive)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync();

        return Ok(transactions);
    }

    /// <summary>
    /// Obtiene una transacción específica por ID.
    /// </summary>
    /// <param name="id">GUID de la transacción</param>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Transaction>> GetTransaction(Guid id)
    {
        var transaction = await _context.Transactions
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id && t.IsActive);

        if (transaction == null)
        {
            return NotFound(new { message = "Transacción no encontrada" });
        }

        return Ok(transaction);
    }

    /// <summary>
    /// Crea una nueva transacción.
    /// AmountBase se calcula automáticamente según Currency y ExchangeRate.
    /// </summary>
    /// <param name="transaction">Datos de la transacción</param>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Transaction>> CreateTransaction(Transaction transaction)
    {
        try
        {
            // Validar que la categoría existe
            var categoryExists = await _context.Categories.AnyAsync(c => c.Id == transaction.CategoryId && c.IsActive);
            if (!categoryExists)
            {
                return BadRequest(new { message = "La categoría especificada no existe" });
            }

            // Generar nuevo ID si no viene
            if (transaction.Id == Guid.Empty)
            {
                transaction.Id = Guid.NewGuid();
            }

            // AmountBase se calcula automáticamente por los backing fields en Transaction
            // No es necesario llamar manualmente a CalculateAmountBase()

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Transacción creada: {TransactionId} - {Amount} {Currency}",
                transaction.Id, transaction.AmountOriginal, transaction.Currency);

            return CreatedAtAction(
                nameof(GetTransaction),
                new { id = transaction.Id },
                transaction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear transacción");
            return BadRequest(new { message = "Error al crear la transacción", error = ex.Message });
        }
    }

    /// <summary>
    /// Actualiza una transacción existente.
    /// </summary>
    /// <param name="id">ID de la transacción</param>
    /// <param name="transaction">Nuevos datos</param>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTransaction(Guid id, Transaction transaction)
    {
        if (id != transaction.Id)
        {
            return BadRequest(new { message = "El ID de la URL no coincide con el ID del objeto" });
        }

        var existingTransaction = await _context.Transactions.FindAsync(id);
        if (existingTransaction == null || !existingTransaction.IsActive)
        {
            return NotFound(new { message = "Transacción no encontrada" });
        }

        try
        {
            // Actualizar propiedades
            existingTransaction.AmountOriginal = transaction.AmountOriginal;
            existingTransaction.Currency = transaction.Currency;
            existingTransaction.ExchangeRate = transaction.ExchangeRate;
            existingTransaction.RateType = transaction.RateType;
            existingTransaction.Type = transaction.Type;
            existingTransaction.Description = transaction.Description;
            existingTransaction.TransactionDate = transaction.TransactionDate;
            existingTransaction.CategoryId = transaction.CategoryId;
            existingTransaction.Notes = transaction.Notes;
            // AmountBase se recalcula automáticamente

            await _context.SaveChangesAsync();

            _logger.LogInformation("Transacción actualizada: {TransactionId}", id);

            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await TransactionExists(id))
            {
                return NotFound();
            }
            throw;
        }
    }

    /// <summary>
    /// Elimina lógicamente una transacción (soft delete).
    /// </summary>
    /// <param name="id">ID de la transacción</param>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTransaction(Guid id)
    {
        var transaction = await _context.Transactions.FindAsync(id);
        if (transaction == null || !transaction.IsActive)
        {
            return NotFound(new { message = "Transacción no encontrada" });
        }

        // Soft delete (IsActive = false)
        transaction.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Transacción eliminada (soft delete): {TransactionId}", id);

        return NoContent();
    }

    /// <summary>
    /// Obtiene transacciones filtradas por rango de fechas.
    /// </summary>
    [HttpGet("by-date-range")]
    public async Task<ActionResult<IEnumerable<Transaction>>> GetTransactionsByDateRange(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        var transactions = await _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.IsActive &&
                       t.TransactionDate >= startDate &&
                       t.TransactionDate <= endDate)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync();

        return Ok(transactions);
    }

    /// <summary>
    /// Obtiene el resumen de gastos/ingresos por categoría.
    /// </summary>
    [HttpGet("summary")]
    public async Task<ActionResult> GetSummary()
    {
        var summary = await _context.Transactions
            .Where(t => t.IsActive)
            .GroupBy(t => t.Category!.Name)
            .Select(g => new
            {
                Category = g.Key,
                TotalUSD = g.Sum(t => t.AmountBase),
                Count = g.Count()
            })
            .ToListAsync();

        return Ok(summary);
    }

    private async Task<bool> TransactionExists(Guid id)
    {
        return await _context.Transactions.AnyAsync(t => t.Id == id && t.IsActive);
    }
}
