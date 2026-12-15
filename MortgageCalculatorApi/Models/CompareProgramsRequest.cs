namespace MortgageApi.Models;

/// <summary>
/// Запрос на сравнение двух ипотечных программ.
/// </summary>
public class CompareProgramsRequest
{
    /// <summary>Стоимость недвижимости</summary>
    public decimal PropertyPrice { get; set; }
    /// <summary>Первоначальный взнос</summary>
    public decimal DownPayment { get; set; }
    /// <summary>Срок в годах</summary>
    public int Years { get; set; }
    /// <summary>Первая программа (Market, Family, IT)</summary>
    public string Program1 { get; set; } = "Market";
    /// <summary>Вторая программа (Market, Family, IT)</summary>
    public string Program2 { get; set; } = "Family";
}