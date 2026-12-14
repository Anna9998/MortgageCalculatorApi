using Microsoft.AspNetCore.Mvc;
using MortgageApi.Models;
using MortgageApi.Services;

namespace MortgageApi.Controllers;

/// <summary>
/// Агрегатор платформы: конвертирует валюту через API ЦБ
/// и передаёт результат в ипотечный калькулятор.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class PlatformController : ControllerBase
{
    private readonly CurrencyService _currency;
    private readonly MortgageValidator _validator;
    private readonly MortgageCalculator _calculator;
    private readonly ProgramService _programs;
    private readonly RateService _rates;

    public PlatformController(
        CurrencyService currency,
        MortgageValidator validator,
        MortgageCalculator calculator,
        ProgramService programs,
        RateService rates)
    {
        _currency = currency;
        _validator = validator;
        _calculator = calculator;
        _programs = programs;
        _rates = rates;
    }

    /// <summary>
    /// Принимает стоимость в валюте, конвертирует в рубли и считает ипотеку.
    /// </summary>
    [HttpPost("calculate-mortgage")]
    public async Task<IActionResult> CalculateMortgage([FromBody] PlatformRequest request)
    {
        // 1. Базовые проверки входных данных
        var errors = new List<string>();
        if (request.Amount <= 0)
            errors.Add("Стоимость должна быть больше 0");
        if (string.IsNullOrWhiteSpace(request.Currency))
            errors.Add("Укажите валюту (RUB, USD, EUR)");
        if (request.Years < 1 || request.Years > 30)
            errors.Add("Срок кредита должен быть от 1 до 30 лет");
        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            // 2. Конвертация валюты в рубли (вызов внешнего API ЦБ)
            string currency = request.Currency.ToUpper();
            decimal exchangeRate = 1m;
            decimal priceInRub = request.Amount;

            if (currency != "RUB")
            {
                exchangeRate = await _currency.GetRateToRubAsync(currency);
                priceInRub = Math.Round(request.Amount * exchangeRate, 2);
            }

            // 3. Собираем запрос для калькулятора с реальной ценой в рублях
            var mortgageRequest = new MortgageRequest
            {
                PropertyPrice = priceInRub,
                DownPayment = request.DownPayment,
                Years = request.Years,
                Program = request.Program ?? "Market",
                Rate = request.Rate,
                PaymentType = request.PaymentType ?? "Annuity"
            };

            // 4. Теперь проверяем полные данные (взнос vs стоимость и т.д.)
            var validationErrors = _validator.Validate(mortgageRequest);
            if (validationErrors.Count > 0)
                return BadRequest(new { errors = validationErrors });

            // 5. Определяем ставку
            decimal rate;
            if (mortgageRequest.Rate.HasValue)
            {
                rate = mortgageRequest.Rate.Value;
            }
            else
            {
                decimal keyRate = await _rates.GetKeyRateAsync();
                var program = _programs.Find(mortgageRequest.Program)!;
                rate = keyRate + program.Surcharge;
            }

            // 6. Расчёт ипотеки (собственное API)
            var result = _calculator.Calculate(mortgageRequest, rate);

            // 7. Объединённый ответ: данные конвертации + расчёт
            return Ok(new
            {
                originalAmount = request.Amount,
                originalCurrency = currency,
                exchangeRate,
                priceInRubles = priceInRub,
                mortgageResult = result
            });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { error = "Сервис ЦБ РФ недоступен: " + ex.Message });
        }
    }
}

/// <summary>Входные данные платформы.</summary>
public class PlatformRequest
{
    /// <summary>Стоимость недвижимости в выбранной валюте</summary>
    public decimal Amount { get; set; }
    /// <summary>Валюта: RUB, USD, EUR</summary>
    public string Currency { get; set; } = "RUB";
    /// <summary>Первоначальный взнос в рублях</summary>
    public decimal DownPayment { get; set; }
    /// <summary>Срок в годах</summary>
    public int Years { get; set; }
    /// <summary>Программа: Market, Family, IT</summary>
    public string? Program { get; set; }
    /// <summary>Ставка (необязательно)</summary>
    public decimal? Rate { get; set; }
    /// <summary>Тип платежа: Annuity или Differentiated</summary>
    public string? PaymentType { get; set; }
}