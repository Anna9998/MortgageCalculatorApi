namespace MortgageApi.Models;

public class MortgageRequest
{
    public decimal PropertyPrice { get; set; }      // стоимость недвижимости
    public decimal DownPayment { get; set; }        // первоначальный взнос
    public int Years { get; set; }                  // срок в годах
    public string Program { get; set; } = "Market"; // Market, Family, IT
    public decimal? Rate { get; set; }              // ставка, необязательная
    public string PaymentType { get; set; } = "Annuity"; // Annuity или Differentiated
}