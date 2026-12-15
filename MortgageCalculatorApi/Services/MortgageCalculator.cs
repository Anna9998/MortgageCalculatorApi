using MortgageApi.Models;

namespace MortgageApi.Services;

public class MortgageCalculator
{
    /// <summary>
    /// Возводит decimal в целую неотрицательную степень без перехода в double.
    /// Нужно, потому что Math.Pow работает только с double, а для денег
    /// важно оставаться в decimal.
    /// </summary>
    private static decimal PowDecimal(decimal baseValue, int exponent)
    {
        decimal result = 1m;
        for (int i = 0; i < exponent; i++)
            result *= baseValue;
        return result;
    }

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
                // PowDecimal вместо Math.Pow — остаёмся в decimal
                decimal k = PowDecimal(1m + monthlyRate, months);
                annuityPayment = loan * monthlyRate * k / (k - 1m);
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
                Payment = Math.Round(principal + interest, 2),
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

    /// <summary>
    /// Рассчитывает эффект досрочного погашения.
    /// </summary>
    public (decimal originalTotal, decimal newTotal, decimal savings, int newMonths, int monthsSaved)
        CalculateEarlyPayment(EarlyPaymentRequest request)
    {
        // Исходный график: считаем на чистом кредите loanAmount
        var originalRequest = new MortgageRequest
        {
            PropertyPrice = request.LoanAmount,
            DownPayment = 0,
            Years = request.Years,
            PaymentType = request.PaymentType
        };
        var original = Calculate(originalRequest, request.Rate);

        int extraMonth = request.ExtraPaymentMonth;
        if (extraMonth < 1 || extraMonth > original.Schedule.Count)
            throw new ArgumentException("Месяц досрочного погашения вне диапазона");

        // Пересчёт графика с досрочным погашением
        decimal balance = request.LoanAmount;
        decimal monthlyRate = request.Rate / 1200m;
        int n = request.Years * 12;
        bool isAnnuity = request.PaymentType == "Annuity";

        decimal monthlyPayment = 0m;
        if (isAnnuity)
        {
            if (monthlyRate == 0m)
            {
                monthlyPayment = request.LoanAmount / n;
            }
            else
            {
                // PowDecimal вместо Math.Pow — убирает CS1503
                decimal k = PowDecimal(1m + monthlyRate, n);
                monthlyPayment = request.LoanAmount * monthlyRate * k / (k - 1m);
            }
            monthlyPayment = Math.Round(monthlyPayment, 2);
        }

        var newSchedule = new List<PaymentRow>();
        int newMonths = 0;

        for (int m = 1; m <= n && balance > 0; m++)
        {
            decimal interest = Math.Round(balance * monthlyRate, 2);
            decimal principal = isAnnuity
                ? Math.Round(monthlyPayment - interest, 2)
                : Math.Round(request.LoanAmount / n, 2);

            if (m == extraMonth)
                principal += request.ExtraPayment;

            if (principal > balance)
                principal = balance;

            balance = Math.Round(balance - principal, 2);
            newMonths++;

            newSchedule.Add(new PaymentRow
            {
                Month = m,
                Payment = Math.Round(principal + interest, 2),
                Interest = interest,
                Principal = principal,
                Balance = balance
            });
        }

        decimal newTotal = newSchedule.Sum(r => r.Payment);
        decimal originalTotal = original.TotalPayment;
        decimal savings = originalTotal - newTotal;
        int monthsSaved = original.Schedule.Count - newMonths;

        return (originalTotal, newTotal, savings, newMonths, monthsSaved);
    }

    /// <summary>
    /// Сравнивает две ипотечные программы.
    /// </summary>
    public (MortgageResult result1, MortgageResult result2, decimal savings, string recommended)
        ComparePrograms(CompareProgramsRequest request, decimal keyRate, ProgramService programs)
    {
        var program1 = programs.Find(request.Program1)
            ?? throw new ArgumentException($"Программа {request.Program1} не найдена");
        var program2 = programs.Find(request.Program2)
            ?? throw new ArgumentException($"Программа {request.Program2} не найдена");

        decimal rate1 = keyRate + program1.Surcharge;
        decimal rate2 = keyRate + program2.Surcharge;

        var mortgageRequest = new MortgageRequest
        {
            PropertyPrice = request.PropertyPrice,
            DownPayment = request.DownPayment,
            Years = request.Years,
            PaymentType = "Annuity"
        };

        var result1 = Calculate(mortgageRequest, rate1);
        var result2 = Calculate(mortgageRequest, rate2);

        decimal savings = result1.Overpayment - result2.Overpayment;
        string recommended = savings > 0 ? request.Program2 : request.Program1;

        return (result1, result2, Math.Abs(savings), recommended);
    }
}