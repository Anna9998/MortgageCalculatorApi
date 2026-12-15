using Microsoft.AspNetCore.Mvc;
using MortgageApi.Models;
using MortgageApi.Services;

namespace MortgageApi.Controllers;

/// <summary>
/// Контроллер ипотечного калькулятора: расчёт кредита, справочник программ,
/// ключевая ставка ЦБ и PDF-отчёт.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MortgageController : ControllerBase
{
    private readonly ProgramService _programs;
    private readonly MortgageValidator _validator;
    private readonly MortgageCalculator _calculator;
    private readonly RateService _rates;
    private readonly PdfReportService _pdf;

    public MortgageController(
        ProgramService programs,
        MortgageValidator validator,
        MortgageCalculator calculator,
        RateService rates,
        PdfReportService pdf)
    {
        _programs = programs;
        _validator = validator;
        _calculator = calculator;
        _rates = rates;
        _pdf = pdf;
    }

    /// <summary>
    /// Возвращает справочник ипотечных программ с надбавками к ставке.
    /// </summary>
    /// <response code="200">Список программ: Market, Family, IT</response>
    [HttpGet("programs")]
    public IActionResult GetPrograms()
    {
        return Ok(_programs.GetAll());
    }

    /// <summary>
    /// Возвращает текущую ключевую ставку Банка России.
    /// </summary>
    /// <response code="200">Ставка получена</response>
    /// <response code="503">Сервис Банка России недоступен</response>
    [HttpGet("key-rate")]
    public async Task<IActionResult> GetKeyRate()
    {
        try
        {
            decimal keyRate = await _rates.GetKeyRateAsync();
            return Ok(new { keyRate });
        }
        catch (Exception)
        {
            return StatusCode(503, new { error = "Сервис Банка России недоступен" });
        }
    }

    /// <summary>
    /// Рассчитывает ипотеку и строит график платежей.
    /// </summary>
    /// <param name="request">Параметры кредита</param>
    /// <response code="200">Расчёт выполнен: платёж, переплата, график</response>
    /// <response code="400">Ошибка во входных данных</response>
    /// <response code="503">ЦБ недоступен, а ставка не указана</response>
    [HttpPost("calculate")]
    public async Task<IActionResult> Calculate([FromBody] MortgageRequest request)
    {
        // 1. проверка данных
        List<string> errors = _validator.Validate(request);
        if (errors.Count > 0)
            return BadRequest(new { errors });

        // 2. определяем ставку
        decimal rate;
        if (request.Rate.HasValue)
        {
            rate = request.Rate.Value;
        }
        else
        {
            try
            {
                decimal keyRate = await _rates.GetKeyRateAsync();
                MortgageProgram program = _programs.Find(request.Program)!;
                rate = keyRate + program.Surcharge;
            }
            catch (Exception)
            {
                return StatusCode(503, new { error = "Банк России недоступен. Укажите ставку вручную" });
            }
        }

        // 3. расчёт
        MortgageResult result = _calculator.Calculate(request, rate);
        return Ok(result);
    }

    /// <summary>
    /// Генерирует PDF-отчёт с параметрами, итогами и графиком платежей за все месяцы.
    /// При наличии полей конвертации добавляет блок «Конвертация валюты (внешний API ЦБ РФ)».
    /// </summary>
    /// <param name="request">Параметры кредита в рублях + необязательные данные о конвертации</param>
    /// <response code="200">PDF-файл сформирован</response>
    /// <response code="400">Ошибка во входных данных</response>
    /// <response code="503">ЦБ недоступен, а ставка не указана</response>
    [HttpPost("report/pdf")]
    public async Task<IActionResult> GeneratePdf([FromBody] PdfReportRequest request)
    {
        // 1. проверка данных
        List<string> errors = _validator.Validate(request);
        if (errors.Count > 0)
            return BadRequest(new { errors });

        // 2. определяем ставку (как в Calculate)
        decimal rate;
        if (request.Rate.HasValue)
        {
            rate = request.Rate.Value;
        }
        else
        {
            try
            {
                decimal keyRate = await _rates.GetKeyRateAsync();
                MortgageProgram program = _programs.Find(request.Program)!;
                rate = keyRate + program.Surcharge;
            }
            catch (Exception)
            {
                return StatusCode(503, new { error = "Банк России недоступен. Укажите ставку вручную" });
            }
        }

        // 3. расчёт
        MortgageResult result = _calculator.Calculate(request, rate);

        // 4. генерация PDF и отдача файла
        byte[] pdfBytes = _pdf.GeneratePdf(request, result);
        return File(pdfBytes, "application/pdf", "mortgage_report.pdf");
    }
    /// <summary>
    /// Рассчитывает эффект досрочного погашения: как изменится график, если внести дополнительную сумму.
    /// </summary>
    /// <param name="request">Параметры кредита и досрочного погашения</param>
    /// <response code="200">Расчёт выполнен: экономия, новый срок</response>
    /// <response code="400">Ошибка во входных данных</response>
    [HttpPost("early-payment")]
    public IActionResult CalculateEarlyPayment([FromBody] EarlyPaymentRequest request)
    {
        // Проверка данных
        var errors = new List<string>();
        if (request.LoanAmount <= 0)
            errors.Add("Сумма кредита должна быть больше 0");
        if (request.Rate < 0 || request.Rate > 100)
            errors.Add("Ставка должна быть от 0 до 100%");
        if (request.Years < 1 || request.Years > 30)
            errors.Add("Срок должен быть от 1 до 30 лет");
        if (request.ExtraPayment <= 0)
            errors.Add("Сумма досрочного погашения должна быть больше 0");
        if (request.ExtraPaymentMonth < 1)
            errors.Add("Месяц досрочного погашения должен быть больше 0");

        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            var (originalTotal, newTotal, savings, newMonths, monthsSaved) =
                _calculator.CalculateEarlyPayment(request);

            return Ok(new
            {
                originalTotalPayment = originalTotal,
                newTotalPayment = newTotal,
                savings,
                newMonths,
                monthsSaved
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Сравнивает две ипотечные программы и показывает разницу в переплате.
    /// </summary>
    /// <param name="request">Параметры кредита и две программы для сравнения</param>
    /// <response code="200">Сравнение выполнено: рекомендованная программа, экономия</response>
    /// <response code="400">Ошибка во входных данных</response>
    /// <response code="503">ЦБ недоступен</response>
    [HttpPost("compare")]
    public async Task<IActionResult> ComparePrograms([FromBody] CompareProgramsRequest request)
    {
        // Проверка данных
        var errors = new List<string>();
        if (request.PropertyPrice <= 0)
            errors.Add("Стоимость должна быть больше 0");
        if (request.DownPayment < 0)
            errors.Add("Взнос не может быть отрицательным");
        if (request.DownPayment >= request.PropertyPrice)
            errors.Add("Взнос должен быть меньше стоимости");
        if (request.Years < 1 || request.Years > 30)
            errors.Add("Срок должен быть от 1 до 30 лет");
        if (string.IsNullOrWhiteSpace(request.Program1))
            errors.Add("Укажите первую программу");
        if (string.IsNullOrWhiteSpace(request.Program2))
            errors.Add("Укажите вторую программу");

        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            decimal keyRate = await _rates.GetKeyRateAsync();
            var (result1, result2, savings, recommended) =
                _calculator.ComparePrograms(request, keyRate, _programs);

            return Ok(new
            {
                program1 = new
                {
                    name = request.Program1,
                    rate = result1.Rate,
                    monthlyPayment = result1.MonthlyPayment,
                    totalPayment = result1.TotalPayment,
                    overpayment = result1.Overpayment
                },
                program2 = new
                {
                    name = request.Program2,
                    rate = result2.Rate,
                    monthlyPayment = result2.MonthlyPayment,
                    totalPayment = result2.TotalPayment,
                    overpayment = result2.Overpayment
                },
                savings,
                recommended
            });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { error = "Банк России недоступен: " + ex.Message });
        }
    }


}