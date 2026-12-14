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
}