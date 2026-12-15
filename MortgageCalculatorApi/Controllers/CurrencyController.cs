using Microsoft.AspNetCore.Mvc;
using MortgageApi.Services;

namespace MortgageApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CurrencyController : ControllerBase
{
    private readonly CurrencyService _currency;

    public CurrencyController(CurrencyService currency)
    {
        _currency = currency;
    }

    /// <summary>
    /// Конвертирует сумму из одной валюты в другую через рубль.
    /// </summary>
    /// <param name="amount">Сумма</param>
    /// <param name="from">Код исходной валюты (USD, EUR и т.д.)</param>
    /// <param name="to">Код целевой валюты (по умолчанию RUB)</param>
    [HttpGet("convert")]
    public async Task<IActionResult> Convert(
        [FromQuery] decimal amount,
        [FromQuery] string from,
        [FromQuery] string to = "RUB")
    {
        try
        {
            decimal fromRate = from.ToUpper() == "RUB"
                ? 1m
                : await _currency.GetRateToRubAsync(from);
            decimal toRate = to.ToUpper() == "RUB"
                ? 1m
                : await _currency.GetRateToRubAsync(to);

            // Сначала переводим в рубли, потом в целевую валюту
            decimal inRub = amount * fromRate;
            decimal result = inRub / toRate;

            return Ok(new
            {
                amount,
                from = from.ToUpper(),
                to = to.ToUpper(),
                result = Math.Round(result, 2),
                fromRate,
                toRate
            });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Возвращает курсы всех доступных валют к рублю.
    /// </summary>
    /// <response code="200">Курсы получены</response>
    /// <response code="503">Сервис ЦБ недоступен</response>
    [HttpGet("rates")]
    public async Task<IActionResult> GetAllRates()
    {
        try
        {
            var rates = await _currency.GetAllRatesAsync();
            return Ok(new { date = DateTime.Today, rates });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { error = ex.Message });
        }
    }
}