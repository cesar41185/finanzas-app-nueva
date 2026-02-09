using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FinanzasApp.Core.Entities;
using FinanzasApp.Core.Enums;
using FinanzasApp.Infrastructure.Data;

namespace FinanzasApp.Api.Controllers;

/// <summary>
/// Controlador REST para gestión de tasas de cambio USD/VES.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ExchangeRatesController : ControllerBase
{
    private readonly FinanzasAppDbContext _context;
    private readonly ILogger<ExchangeRatesController> _logger;

    public ExchangeRatesController(
        FinanzasAppDbContext context,
        ILogger<ExchangeRatesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todas las tasas de cambio activas.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ExchangeRate>>> GetExchangeRates()
    {
        var rates = await _context.ExchangeRates
            .Where(r => r.IsActive)
            .OrderByDescending(r => r.Date)
            .ToListAsync();

        return Ok(rates);
    }

    /// <summary>
    /// Obtiene la tasa de cambio para una fecha y tipo específico.
    /// </summary>
    [HttpGet("by-date")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExchangeRate>> GetExchangeRateByDate(
        [FromQuery] DateOnly date,
        [FromQuery] RateType rateType = RateType.BCV)
    {
        var rate = await _context.ExchangeRates
            .Where(r => r.Date == date && r.RateType == rateType && r.IsDefault && r.IsActive)
            .FirstOrDefaultAsync();

        if (rate == null)
        {
            return NotFound(new { message = $"No se encontró tasa {rateType} para la fecha {date}" });
        }

        return Ok(rate);
    }

    /// <summary>
    /// Obtiene la tasa de cambio más reciente por tipo.
    /// </summary>
    [HttpGet("latest")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExchangeRate>> GetLatestExchangeRate(
        [FromQuery] RateType rateType = RateType.BCV)
    {
        var rate = await _context.ExchangeRates
            .Where(r => r.RateType == rateType && r.IsActive)
            .OrderByDescending(r => r.Date)
            .FirstOrDefaultAsync();

        if (rate == null)
        {
            return NotFound(new { message = $"No hay tasas de tipo {rateType} registradas" });
        }

        return Ok(rate);
    }

    /// <summary>
    /// Crea una nueva tasa de cambio.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExchangeRate>> CreateExchangeRate(ExchangeRate exchangeRate)
    {
        try
        {
            // Validar que la tasa sea mayor a cero
            if (exchangeRate.Rate <= 0)
            {
                return BadRequest(new { message = "La tasa debe ser mayor a cero" });
            }

            // Si se marca como default, desmarcar otras tasas del mismo día y tipo
            if (exchangeRate.IsDefault)
            {
                var existingDefaults = await _context.ExchangeRates
                    .Where(r => r.Date == exchangeRate.Date &&
                               r.RateType == exchangeRate.RateType &&
                               r.IsDefault &&
                               r.IsActive)
                    .ToListAsync();

                foreach (var rate in existingDefaults)
                {
                    rate.IsDefault = false;
                }
            }

            if (exchangeRate.Id == Guid.Empty)
            {
                exchangeRate.Id = Guid.NewGuid();
            }

            _context.ExchangeRates.Add(exchangeRate);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Tasa de cambio creada: {Date} - {RateType} - {Rate}",
                exchangeRate.Date, exchangeRate.RateType, exchangeRate.Rate);

            return CreatedAtAction(
                nameof(GetExchangeRateByDate),
                new { date = exchangeRate.Date, rateType = exchangeRate.RateType },
                exchangeRate);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear tasa de cambio");
            return BadRequest(new { message = "Error al crear la tasa de cambio", error = ex.Message });
        }
    }

    /// <summary>
    /// Actualiza una tasa de cambio existente.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateExchangeRate(Guid id, ExchangeRate exchangeRate)
    {
        if (id != exchangeRate.Id)
        {
            return BadRequest(new { message = "El ID no coincide" });
        }

        var existingRate = await _context.ExchangeRates.FindAsync(id);
        if (existingRate == null || !existingRate.IsActive)
        {
            return NotFound(new { message = "Tasa de cambio no encontrada" });
        }

        try
        {
            existingRate.Date = exchangeRate.Date;
            existingRate.RateType = exchangeRate.RateType;
            existingRate.Rate = exchangeRate.Rate;
            existingRate.Source = exchangeRate.Source;
            existingRate.Notes = exchangeRate.Notes;
            existingRate.IsDefault = exchangeRate.IsDefault;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Tasa de cambio actualizada: {ExchangeRateId}", id);

            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await ExchangeRateExists(id))
            {
                return NotFound();
            }
            throw;
        }
    }

    /// <summary>
    /// Elimina lógicamente una tasa de cambio (soft delete).
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteExchangeRate(Guid id)
    {
        var rate = await _context.ExchangeRates.FindAsync(id);
        if (rate == null || !rate.IsActive)
        {
            return NotFound(new { message = "Tasa de cambio no encontrada" });
        }

        rate.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Tasa de cambio eliminada (soft delete): {ExchangeRateId}", id);

        return NoContent();
    }

    private async Task<bool> ExchangeRateExists(Guid id)
    {
        return await _context.ExchangeRates.AnyAsync(r => r.Id == id && r.IsActive);
    }
}
