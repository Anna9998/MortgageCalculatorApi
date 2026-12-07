namespace MortgageApi.Models;

public class MortgageProgram
{
    public string Name { get; set; } = "";      // Market, Family, IT
    public string Title { get; set; } = "";     // название для пользователя
    public decimal Surcharge { get; set; }      // надбавка к ключевой ставке, % годовых
}