namespace MortgageApi.Models;

/// <summary>
/// Запрос на PDF-отчёт: параметры кредита в рублях
/// плюс необязательные данные о конвертации валюты.
/// </summary>
public class PdfReportRequest : MortgageRequest
{
    /// <summary>Исходная валюта ввода (RUB, USD, EUR)</summary>
    public string? SourceCurrency { get; set; }

    /// <summary>Исходная стоимость в валюте ввода</summary>
    public decimal? SourceAmount { get; set; }

    /// <summary>Исходный взнос в валюте ввода</summary>
    public decimal? SourceDownPayment { get; set; }

    /// <summary>Курс ЦБ РФ, по которому прошла конвертация</summary>
    public decimal? ExchangeRate { get; set; }
}