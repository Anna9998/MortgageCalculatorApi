using Microsoft.AspNetCore.Mvc;
using MortgageApi.Models;
using MortgageApi.Services;

namespace MortgageApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MortgageController : ControllerBase
{
    private readonly ProgramService _programs;
    private readonly MortgageValidator _validator;
    private readonly MortgageCalculator _calculator;
    private readonly RateService _rates;

    public MortgageController(
        ProgramService programs,
        MortgageValidator validator,
        MortgageCalculator calculator,
        RateService rates)
    {
        _programs = programs;
        _validator = validator;
        _calculator = calculator;
        _rates = rates;
    }

    // GET api/mortgage/programs
    [HttpGet("programs")]
    public IActionResult GetPrograms()
    {
        return Ok(_programs.GetAll());
    }

    // GET api/mortgage/key-rate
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

    // POST api/mortgage/calculate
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
}