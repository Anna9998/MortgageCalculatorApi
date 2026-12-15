namespace MortgageApi.Models;

/// <summary>
/// Запрос на расчёт досрочного погашения.
/// </summary>
public class EarlyPaymentRequest
{
    /// <summary>Сумма кредита</summary>
    public decimal LoanAmount { get; set; }
    /// <summary>Ставка, % годовых</summary>
    public decimal Rate { get; set; }
    /// <summary>Срок в годах</summary>
    public int Years { get; set; }
    /// <summary>Тип платежа: Annuity или Differentiated</summary>
    public string PaymentType { get; set; } = "Annuity";
    /// <summary>Сумма досрочного погашения</summary>
    public decimal ExtraPayment { get; set; }
    /// <summary>Месяц, в котором вносится досрочное погашение (1-based)</summary>
    public int ExtraPaymentMonth { get; set; }
}