using Microsoft.AspNetCore.Mvc;
using MortgageApi.Models;
using MortgageApi.Services;

namespace MortgageApi.Controllers;

/// <summary>
/// Агрегатор платформы: конвертирует цену и взнос из валюты в рубли
/// через API ЦБ и передаёт результат в ипотечный калькулятор.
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
    /// Принимает цену и взнос в выбранной валюте, конвертирует в рубли и считает ипотеку.
    /// </summary>
    [HttpPost("calculate-mortgage")]
    public async Task<IActionResult> CalculateMortgage([FromBody] PlatformRequest request)
    {
        // 1. Базовые проверки
        var errors = new List<string>();
        if (request.Amount <= 0)
            errors.Add("Стоимость должна быть больше 0");
        if (string.IsNullOrWhiteSpace(request.Currency))
            errors.Add("Укажите валюту (RUB, USD, EUR)");
        if (request.Years < 1 || request.Years > 30)
            errors.Add("Срок кредита должен быть от 1 до 30 лет");
        if (request.DownPayment < 0)
            errors.Add("Первоначальный взнос не может быть отрицательным");
        if (request.DownPayment >= request.Amount)
            errors.Add("Первоначальный взнос должен быть меньше стоимости");
        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            // 2. Один курс ЦБ для обеих сумм
            string currency = request.Currency.ToUpper();
            decimal exchangeRate = 1m;
            if (currency != "RUB")
                exchangeRate = await _currency.GetRateToRubAsync(currency);

            decimal priceInRub = Math.Round(request.Amount * exchangeRate, 2);
            decimal downInRub = Math.Round(request.DownPayment * exchangeRate, 2);

            // 3. Запрос для калькулятора — уже в рублях
            var mortgageRequest = new MortgageRequest
            {
                PropertyPrice = priceInRub,
                DownPayment = downInRub,
                Years = request.Years,
                Program = request.Program ?? "Market",
                Rate = request.Rate,
                PaymentType = request.PaymentType ?? "Annuity"
            };

            // 4. Полная проверка в рублях
            var validationErrors = _validator.Validate(mortgageRequest);
            if (validationErrors.Count > 0)
                return BadRequest(new { errors = validationErrors });

            // 5. Ставка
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

            // 6. Расчёт
            var result = _calculator.Calculate(mortgageRequest, rate);

            // 7. Объединённый ответ
            return Ok(new
            {
                originalAmount = request.Amount,
                originalDownPayment = request.DownPayment,
                originalCurrency = currency,
                exchangeRate,
                priceInRubles = priceInRub,
                downPaymentInRubles = downInRub,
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
    /// <summary>Первоначальный взнос В ТОЙ ЖЕ валюте, что и стоимость</summary>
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