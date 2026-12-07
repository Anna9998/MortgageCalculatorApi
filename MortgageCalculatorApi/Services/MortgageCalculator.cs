using MortgageApi.Models;

namespace MortgageApi.Services;

public class MortgageCalculator
{
    public MortgageResult Calculate(MortgageRequest r, decimal rate)
    {
        decimal loan = r.PropertyPrice - r.DownPayment;
        int months = r.Years * 12;
        decimal monthlyRate = rate / 100m / 12m;
        bool annuity = string.Equals(r.PaymentType, "Annuity", StringComparison.OrdinalIgnoreCase);

        // Ежемесячный платёж для аннуитета
        decimal annuityPayment = 0;
        if (annuity)
        {
            if (monthlyRate == 0)
            {
                annuityPayment = loan / months;
            }
            else
            {
                decimal k = (decimal)Math.Pow(1 + (double)monthlyRate, months);
                annuityPayment = loan * monthlyRate * k / (k - 1);
            }
            annuityPayment = Math.Round(annuityPayment, 2);
        }

        var schedule = new List<PaymentRow>();
        decimal balance = loan;

        for (int month = 1; month <= months; month++)
        {
            decimal interest = Math.Round(balance * monthlyRate, 2);
            decimal principal;

            if (annuity)
                principal = annuityPayment - interest;
            else
                principal = Math.Round(loan / months, 2);

            // в последний месяц гасим остаток полностью
            if (month == months)
                principal = balance;

            balance = balance - principal;

            schedule.Add(new PaymentRow
            {
                Month = month,
                Payment = principal + interest,
                Interest = interest,
                Principal = principal,
                Balance = balance
            });
        }

        decimal total = schedule.Sum(row => row.Payment);

        return new MortgageResult
        {
            LoanAmount = loan,
            Rate = rate,
            MonthlyPayment = schedule[0].Payment,
            TotalPayment = total,
            Overpayment = total - loan,
            Schedule = schedule
        };
    }
}