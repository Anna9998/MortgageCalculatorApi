using MortgageApi.Models;

namespace MortgageApi.Services;

public class MortgageValidator
{
    private readonly ProgramService _programs;

    public MortgageValidator(ProgramService programs)
    {
        _programs = programs;
    }

    public List<string> Validate(MortgageRequest r)
    {
        var errors = new List<string>();

        if (r.PropertyPrice <= 0)
            errors.Add("Стоимость недвижимости должна быть больше 0");

        if (r.DownPayment < 0)
            errors.Add("Первоначальный взнос не может быть отрицательным");

        if (r.DownPayment >= r.PropertyPrice)
            errors.Add("Первоначальный взнос должен быть меньше стоимости недвижимости");

        if (r.Years < 1 || r.Years > 30)
            errors.Add("Срок кредита должен быть от 1 до 30 лет");

        if (r.Rate.HasValue && (r.Rate.Value < 0 || r.Rate.Value > 100))
            errors.Add("Ставка должна быть от 0 до 100 процентов");

        if (_programs.Find(r.Program) == null)
            errors.Add("Неизвестная программа. Допустимо: Market, Family, IT");

        bool annuity = string.Equals(r.PaymentType, "Annuity", StringComparison.OrdinalIgnoreCase);
        bool differentiated = string.Equals(r.PaymentType, "Differentiated", StringComparison.OrdinalIgnoreCase);
        if (!annuity && !differentiated)
            errors.Add("Тип платежа должен быть Annuity или Differentiated");

        return errors;
    }
}