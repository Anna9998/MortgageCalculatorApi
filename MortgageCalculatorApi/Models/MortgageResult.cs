namespace MortgageApi.Models;

public class MortgageResult
{
    public decimal LoanAmount { get; set; }
    public decimal Rate { get; set; }
    public decimal MonthlyPayment { get; set; }   // при дифференцированном - первый платёж
    public decimal TotalPayment { get; set; }
    public decimal Overpayment { get; set; }
    public List<PaymentRow> Schedule { get; set; } = new List<PaymentRow>();
}